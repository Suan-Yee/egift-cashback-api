# EGift project components

EGift is a single ASP.NET Core REST API backed by MySQL. It supports eGift catalog management, SELF and GIFT checkout, bulk ticket issuance, and merchant redemption. It targets .NET 11 and uses EF Core 11 with Oracle’s MySQL provider.

## Request flow

```mermaid
flowchart LR
    A[Postman or API client] --> B[ASP.NET Core middleware]
    B --> C[Controllers and request contracts]
    C --> D[Application services]
    D --> E[EF Core AppDbContext]
    E --> F[(MySQL)]
```

| Component | Responsibility |
| --- | --- |
| [`Program.cs`](../EGift.Api/Program.cs) | Wires dependency injection, JWT authentication, rate limiting, exception handling, and OpenAPI. `DatabaseInitializer` checks the schema before `AccountSeeder` creates any configured demo accounts. |
| [`Controllers/`](../EGift.Api/Controllers), [`Contracts/`](../EGift.Api/Contracts), and [`Responses/`](../EGift.Api/Responses) | Controllers bind HTTP requests, enforce route roles, and call services. Contracts describe the JSON fields and input validation. `ApiControllerBase` and the response handlers map results and failures to HTTP status codes and response bodies. |
| [`Services/`](../EGift.Api/Services) | Implements the business rules and controls transaction boundaries. For example, checkout calculates and saves an order, while payment owns the transaction for stock, order status, and tickets. |
| [`Data/`](../EGift.Api/Data) and [`Models/`](../EGift.Api/Models) | Maps the seven application tables. Services use a scoped `AppDbContext` for queries and writes. EF Core mappings describe how the models persist, and MySQL constraints enforce data integrity. |
| [`Security/`](../EGift.Api/Security) and [`Validation/`](../EGift.Api/Validation) | Handles JWT issuance, promo-code generation and protection, QR rendering, and validation of international phone numbers. |

## Authentication and access

| Caller | Endpoints and responsibilities |
| --- | --- |
| Public | `POST /api/auth/register` and `POST /api/auth/login`. Registration creates a customer. |
| Refresh session | `POST /api/auth/refresh` and `POST /api/auth/logout` use the refresh cookie. |
| Signed-in account | Read the eGift catalog and payment methods, request a quote, and access tickets linked to the account’s phone. |
| Admin | Create, edit, or deactivate an eGift. Issue ticket batches. Admins can also see inactive and expired eGifts in the catalog. |
| Customer | Check out, simulate payment for an owned order, and view paid order history. |
| Merchant | Verify and redeem promo codes. The service checks the merchant role against the current user record. |

[`AuthService`](../EGift.Api/Services/AuthService.cs) stores hashed passwords. Login returns a JWT valid for 15 minutes. The refresh token travels in a secure, HttpOnly cookie, and MySQL stores its hash. Refresh rotates the token within the original seven-day session window. Logout revokes the current refresh session and clears the cookie. Existing access tokens expire on their original schedule.

## Catalog, pricing, and eGift updates

[`EgiftService`](../EGift.Api/Services/EgiftService.cs) assigns the card number on creation. An eGift stores its face value, selling price, expiry, quantity, and separate purchase limits. Creation returns `201` and the eGift’s `publicId`. Updates require the current `version`. A stale version returns `409`, and the quantity cannot be reduced below the number already sold or issued. Setting the status to `INACTIVE` removes the eGift from the customer catalog and blocks new issuance.

[`EgiftPricing`](../EGift.Api/Services/EgiftPricing.cs) supplies the same calculation to quotes and checkout. It applies the fixed 5% KBZPay discount or the eGift’s configured discount when the payment method has no fixed discount. It rounds the per-unit discount to two decimal places before multiplying by quantity. For an eGift with a face value of `10.00` and a selling price of `8.00`, one KBZPay purchase costs `7.60`. The issued ticket still has a face value of `10.00`.

## Checkout and simulated payment

1. **Checkout.** `POST /api/orders/checkout` checks that the eGift and payment method are available. SELF uses the signed-in buyer’s name and phone. GIFT requires a recipient name and a different phone number. [`OrderService`](../EGift.Api/Services/OrderService.cs) writes a `PENDING` order with the price, face value, expiry, and recipient captured at checkout. Stock remains available until payment.
2. **Retry.** Checkout scopes the idempotency key to the buyer. Reusing the key for the same checkout returns the existing order. Reusing it for different checkout details returns `409`.
3. **Payment.** The buyer sends the order’s `publicId` to `POST /api/orders/{publicId}/pay`. Payment simulation must be enabled in Development. Pending orders older than 30 minutes require a new checkout with a fresh idempotency key. The service checks the order expiry and uses [`EgiftStock`](../EGift.Api/Data/EgiftStock.cs) to increment `sold` only while the eGift is active, unexpired, and has enough stock.
4. **Limits and fulfillment.** Within the same transaction, payment checks the buyer’s paid quantity for the same eGift and purchase type. For GIFT, it also checks the total paid gift quantity for that recipient phone across buyers. It marks the order `PAID`, creates one ticket per unit, and commits. A failed check or insert rolls back the stock change. Paying an already paid order returns the existing result without issuing more tickets.
5. **History.** `GET /api/orders/history` shows the signed-in customer’s paid orders newest first. Order responses mask the recipient’s phone number.

## Bulk issuance, wallet, and redemption

[`TicketBatchService`](../EGift.Api/Services/TicketBatchService.cs) accepts one eGift and a list of recipient phones and quantities. The total must be between 1 and 1,000. It increments stock usage, inserts the batch, and saves every ticket in one transaction. It scopes the idempotency key to the admin and compares a request fingerprint before replaying an existing batch. A matching retry returns the same batch ID and total. A different payload with that key returns `409`.

[`TicketIssuer`](../EGift.Api/Services/TicketIssuer.cs) builds tickets for both paid orders and administrative batches. Each promo code has six digits followed by five uppercase letters. The database enforces a unique promo lookup across both issuance paths. The ticket stores a lookup value for verification and an encrypted copy so the recipient can retrieve the code. [`TicketService`](../EGift.Api/Services/TicketService.cs) matches the signed-in account’s phone to `tickets.owner_phone`. The recipient can register after issuance. The unused list includes active, unexpired tickets. The used list shows redeemed tickets. The QR endpoint renders a PNG from the ticket’s promo code.

[`MerchantPromoService`](../EGift.Api/Services/MerchantPromoService.cs) validates code format and looks up the ticket. Verification checks that the ticket is active and unexpired without changing it. Redemption updates it from `ACTIVE` to `USED` only while it still meets those conditions, and records the merchant and redemption time. If two requests race, only one can redeem the ticket. A subsequent redemption returns `409`.

## Database relationships and public IDs

| Table | What it stores and how it connects |
| --- | --- |
| `users` | Phone, hashed password, and role. An account can buy orders, create eGifts or batches, or redeem tickets according to its role. |
| `refresh_tokens` | Hashed refresh tokens linked to a user, with expiry, revocation, and replacement metadata. |
| `egifts` | Catalog definition, pricing, expiry, purchase limits, stock, and update version. `sold` includes paid orders and tickets issued in batches. |
| `payment_methods` | Active payment codes and optional fixed discount. Each order references the selected method. |
| `orders` | Buyer, eGift, payment method, pricing and recipient snapshots, idempotency key, and payment status. |
| `ticket_batches` | Admin, eGift, requested total, idempotency key, and request fingerprint. |
| `tickets` | Recipient phone, expiry, face value, protected promo code, and redemption status. A database constraint requires exactly one source, either `order_id` or `batch_id`. |

The API returns `publicId` so clients can chain requests using stable identifiers. The eGift ID feeds checkout and batch issuance, the order ID feeds payment, and the ticket ID feeds detail and QR requests. The batch ID identifies the result on retries. MySQL uses the internal numeric IDs for foreign keys. The [ERD](../DB/egift.png) shows the relationships, and the [database backup](../DB/egift-assessment.sql) contains the schema and payment-method seed data.

## Run the assessment

Use the [README setup](../README.md#run-the-current-api-locally), then import the [Postman collection](../postman/EGift.postman_collection.json) and [environment](../postman/EGift.Local.postman_environment.json). The default run covers all 19 application endpoints and the [OpenAPI document](openapi.json) in 26 requests. It pays both orders, issues 1,000 batch tickets, retrieves a QR image, and redeems one ticket. In the verified MySQL run, this produced two paid orders, 1,002 tickets, and one redemption.

Payment is simulated in Development. The assessment validates phone number format and intentionally leaves phone ownership verification out of scope.
