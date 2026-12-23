# EGift project guide for Java developers

This guide explains the current EGift API from an incoming HTTP request to the MySQL rows it reads and writes. Start with the architecture and C# sections, then follow the customer and merchant workflows. The examples use local development data and illustrative IDs.

## 1. What the application does

An administrator creates eGift products and can issue tickets in bulk. A customer browses products, checks a quote, creates a self or gift order, and pays through a simulated payment flow. Payment creates tickets linked to the recipient's phone. The owner can retrieve ticket details and a QR image. A merchant can verify and redeem a promo code.

Phone numbers must use valid international E.164 format with a country code. The API validates the numbering plan using libphonenumber. There is no OTP ownership verification. Payment is simulated and no external payment provider is contacted.

## 2. Project map

| Location | Responsibility | Familiar Java equivalent |
| --- | --- | --- |
| `EGift.Api/Program.cs` | Startup, DI, authentication and middleware | Spring Boot application and security configuration |
| `Controllers/` | Routes, HTTP status and response handling | `@RestController` |
| `Contracts/` | Request and response types | DTOs and Java records |
| `Services/` | Business rules and database operations | `@Service` |
| `Services/Interfaces/` | Service contracts | Java interfaces |
| `Models/` | Persistent entities and enums | JPA entities and enums |
| `Data/AppDbContext.cs` | EF Core database session and entity sets | EntityManager with a unit of work |
| `Data/Configurations/` | Per-entity table and column mappings | JPA mapping configuration |
| `Security/` | JWT creation, promo protection and QR generation | Security and cryptography components |
| `Responses/` | Validation and exception response formatting | Controller advice and error handling |
| `egift_schema.sql` | Initial MySQL schema | Database initialization SQL |

There is one API process. Services use EF Core directly through `AppDbContext`. A custom repository layer is not present. All services share the same database context within a request when resolved from the same DI scope.

## 3. C# essentials in this codebase

- `public sealed class` declares a publicly accessible class that cannot be inherited.
- `class OrderService(AppDbContext db, PromoCodeProtector protector)` uses a primary constructor. DI supplies the dependencies, and the class can use the parameters in its methods.
- `IOrderService` is an interface. `OrderService : IOrderService` implements it. The container maps one to the other.
- `record` is convenient for DTOs with value-based equality. For example, `RegisterResponse(string PublicId)` declares a response property.
- `string?` and `DateTime?` allow null. `string.Empty` is an empty string and differs from null.
- `Task<T>` represents an asynchronous operation returning T. `await` waits without blocking the request thread during asynchronous I/O. It resembles Java asynchronous composition with futures.
- `CancellationToken ct` lets database operations observe request cancellation when passed to EF Core.
- `decimal` and literals such as `100m` are used for money. `DateOnly` holds a date without a time.
- Lambdas such as `x => x.PublicId == id` resemble Java lambdas. EF Core translates supported query expressions into SQL.
- `[Authorize]`, `[HttpGet]` and `[Required]` are attributes. They resemble Java annotations.
- `using` imports namespaces. `await using` disposes an asynchronous resource such as a transaction.
- `Task<ActionResult<ApiResponse<T>>>` describes an asynchronous controller action whose successful JSON payload contains T.

## 4. Startup and dependency injection

Read `Program.cs` first. The application registers controllers, OpenAPI, exception handling, the MySQL EF provider, services, JWT authentication and authorization. It obtains connection and security settings from configuration. Local development uses .NET User Secrets.

`AddDbContext<AppDbContext>` registers the context with a scoped lifetime. `AddScoped<IOrderService, OrderService>()` tells the container which implementation to supply per scope. Controllers request interfaces in their constructors. `PromoCodeProtector` is registered as a singleton with configured keys.

The middleware pipeline handles exceptions, HTTPS redirection, status-code response bodies, authentication and authorization before controller execution. Authentication validates the bearer token. Authorization checks endpoint requirements such as ADMIN or CUSTOMER. An unauthenticated request typically gets 401, and an authenticated caller with the wrong role gets 403.

## 5. Follow a request

```mermaid
flowchart TD
    A[HTTP client] --> B[ASP.NET Core middleware]
    B --> C[JWT authentication and authorization]
    C --> D[Controller and model binding]
    D --> E[Service interface and implementation]
    E --> F[AppDbContext and EF Core]
    F --> G[(MySQL)]
    G --> F
    F --> E
    E --> D
    D --> H[HTTP response]
```

For example, `POST /api/orders/checkout` requires a CUSTOMER token. ASP.NET binds JSON to `CheckoutRequest` and validates its attributes. `OrdersController` obtains the user's subject claim and calls `IOrderService.Checkout`. `OrderService` queries the user, gift, payment method and existing idempotency key, then saves a pending order. The controller converts the service result into a response envelope.

`ServiceResult<T>` contains either a value or a `ServiceFailure`. `ApiControllerBase` maps failures to HTTP statuses. Success JSON contains `success`, `message`, `data` and a UTC `timestamp`. Errors contain a code and message. Validation errors include field messages, and server errors include a trace ID for log correlation. The HTTP status is carried by the HTTP response.

## 6. Database and EF Core

`AppDbContext` exposes seven `DbSet<T>` properties. It loads the mapping classes from the assembly using `ApplyConfigurationsFromAssembly`. Each class implements `IEntityTypeConfiguration<T>`. The mappings define table names, columns, indexes, conversions and relationships. The context also configures the DateOnly conversion.

| Table | Meaning |
| --- | --- |
| users | Accounts, phone, password hash and role |
| refresh_tokens | Hashed refresh tokens and rotation links |
| egifts | Product price, face value, availability and limits |
| payment_methods | Supported payment codes and fixed discounts |
| orders | Pending and paid purchases with price snapshots |
| ticket_batches | Administrative bulk issuance and idempotency |
| tickets | Individual tickets, owner phone, protected promo and redemption |

An order references a user, eGift and payment method. A ticket belongs to an order or a batch. A redeemed ticket records the merchant user ID. The schema contains unique constraints for ticket identifiers and promo lookups.

`AsNoTracking()` is useful for read-only queries. Tracked entities can be modified and persisted with `SaveChangesAsync()`. `ExecuteUpdateAsync()` writes directly in SQL without loading tracked entities. An explicit transaction groups multiple writes. Database constraints remain the final protection against duplicates under concurrent requests.

The SQL script initializes a fresh database. Editing it does not automatically alter an existing Docker volume. Existing databases require an appropriate schema update or an authorized reset.

## 7. Start locally

Use the .NET 11 SDK, Docker Desktop, MySQL 8 and PowerShell 7. Follow the setup commands in [README.md](README.md) to create local password files and set User Secrets. Start MySQL and the API from the repository root.

```powershell
docker compose up -d --wait
dotnet run --project EGift.Api --launch-profile https
```

The HTTPS profile uses `https://localhost:8080` and redirects HTTP requests from port 5080. OpenAPI is available in Development at `/openapi/v1.json`. Trust the development certificate with `dotnet dev-certs https --trust` if needed.

Connect Workbench to `127.0.0.1:3308`, user `egift_app`, schema `egift_dev`. The local password is in `.egift-docker/mysql-app-password`. Keep password files and keys out of Git. Docker stores MySQL data in its named volume. The API runs on the host and connects using `ConnectionStrings:Default`.

## 8. Register, login and refresh

1. Call `POST /api/auth/register` with name, phone and password.
2. `AuthService.Register` trims the phone, checks uniqueness, hashes the password with ASP.NET Core `PasswordHasher<User>` and saves a CUSTOMER.
3. Call `POST /api/auth/login` with the same phone and password. The service verifies the stored hash, saves a hash of a random refresh token and creates a signed JWT.
4. Send `Authorization: Bearer <accessToken>` on protected requests. JWT validation checks signature, issuer, audience and lifetime.
5. Call `POST /api/auth/refresh` with the secure refresh cookie and no body. The service revokes the old token and links it to its replacement. Reuse of a revoked token revokes its replacement chain.

```json
{"name":"Alex","phone":"+12025550123","password":"LocalDemo123!"}
```

```json
{"phone":"+12025550123","password":"LocalDemo123!"}
```

The access token lasts 15 minutes and appears in `data.accessToken`. The refresh token is sent in the HttpOnly, Secure, SameSite=Strict `__Secure-egift-refresh` cookie. Refresh tokens normally last seven days, with a 30-day session cap measured from the first token's creation time. The service follows replacement links backward to find that time. Retain the token history while the session can remain active. Login and refresh responses use `Cache-Control: no-store`. The subject identifies the user's public ID and the role claim controls authorization.

For local testing, promote a disposable account in MySQL and log in again to obtain the new role claim.

```sql
UPDATE users SET role = 'ADMIN' WHERE phone = '+12025550123';
```

Use MERCHANT for a separate merchant test account. Registration does not accept a role. Phone numbers are compared as stored. Use the international format with a leading plus sign across workflows, for example +959421234567.

## 9. eGift catalog and quotes

An ADMIN calls `POST /api/egifts` to create a product. The server generates the card number and returns 201 with a Location header. The stored number is formatted for the API as `GC-XXXX-XXXX-XXXX-XXXX`. The number cannot be supplied through the request DTO.

```json
{
  "title": "Coffee gift",
  "amount": 10,
  "sellingPrice": 8,
  "otherDiscountPercent": 0,
  "quantity": 2000,
  "expiryDate": "2030-12-31",
  "selfMaxBuyLimit": 10,
  "giftMaxBuyLimit": 10,
  "giftPerRecipientLimit": 5,
  "status": "ACTIVE"
}
```

Use `data.publicId` for subsequent routes. Authenticated users can list or retrieve active, unexpired products. Admins can also see inactive products. `PUT /api/egifts/{publicId}` requires the current version. The version is a concurrency token and increments on update. Quantity cannot fall below sold stock. Create and update use separate request types. Catalog responses omit admin fields.

`GET /api/payment-methods` lists active methods. `GET /api/egifts/{publicId}/quote?method=KBZPAY&quantity=2` calculates a quote. A fixed method discount takes precedence over the gift's other discount. The subtotal uses selling price times quantity. The per-unit discount is rounded to two decimals before multiplication. A quote checks availability without reserving stock.

## 10. Checkout and payment

Send a CUSTOMER token to `POST /api/orders/checkout`.

```json
{
  "egiftPublicId": "<gift-public-id>",
  "paymentMethodCode": "KBZPAY",
  "buyType": "SELF",
  "quantity": 2,
  "idempotencyKey": "checkout-001"
}
```

For a gift, use `GIFT` and supply `recipientName` and `recipientPhone`. For SELF, omit both recipient fields. The service takes the buyer's identity from the authenticated user. A repeated key with the same request returns the existing order. A changed request with that key returns 409. Checkout saves a PENDING order with price and recipient snapshots.

Then call `POST /api/orders/{publicId}/pay` using the same customer's token. This is a simulated payment. The service checks ownership and opens a ReadCommitted transaction. It updates the eGift stock atomically, checks purchase limits using PAID orders, marks the order PAID and inserts the tickets. It commits after all steps succeed. An early failure disposes the uncommitted transaction. Repeating payment for a paid order returns its existing result.

The stock update serializes competing payments for the same eGift. Pending orders do not reserve stock. A payment can therefore fail if availability changed after checkout. Buyer limits are calculated separately for self and gift purchases, and gifts also have a per-recipient limit.

`GET /api/orders/history?skip=0&take=50` returns the customer's paid orders. The page size must be between 1 and 100.

## 11. Bulk issuance

An ADMIN calls `POST /api/ticket-batches` with a gift ID, an idempotency key and recipient quantities.

```json
{
  "egiftPublicId": "<gift-public-id>",
  "idempotencyKey": "batch-001",
  "recipients": [{"phone":"+12025550123","quantity":1000}]
}
```

The service validates recipient phone format and a total of at most 1,000, checks the admin and hashes the request for idempotency. It updates stock, inserts the batch and generates tickets in a transaction. An identical replay returns the batch; changing the request with the same key returns 409. This implementation completes the work during the request and returns 200 with the batch status and total.

## 12. Tickets, QR and merchant redemption

`GET /api/tickets?status=unused&skip=0&take=50` returns tickets whose owner phone matches the authenticated user's stored phone. The optional status is `unused` or `used`. Unused includes active tickets that have not expired. Call GET /api/tickets/{publicId} to retrieve the owner's decrypted promo code. Ticket lists omit the code.

`GET /api/tickets/{publicId}/qr` returns PNG bytes for an owned ticket. The server decrypts the promo code and generates the QR image with QRCoder. The response uses `image/png` and `Cache-Control: no-store`.

The promo code consists of six digits followed by five uppercase letters. Secure random generation produces codes, and a unique database index protects the lookup against duplicates. `PromoCodeProtector` uses HMAC-SHA256 for lookup and AES-GCM for encryption. Preserve both configured keys when restoring issued tickets.

A MERCHANT submits the code to `POST /api/merchant/promo-codes/verify` with `{"promoCode":"123456ABCDE"}`. Verification checks the code and ticket availability without consuming it. Call `POST /api/merchant/promo-codes/redeem` with the same body to atomically change an active, unexpired ticket to USED and record the merchant and time. A second redemption returns 409.

## 13. Endpoint reference

| Method | Route | Access |
| --- | --- | --- |
| POST | /api/auth/register | Public |
| POST | /api/auth/login | Public |
| POST | /api/auth/refresh | Refresh cookie required |
| GET | /api/egifts | Authenticated |
| GET | /api/egifts/{publicId} | Authenticated |
| POST | /api/egifts | ADMIN |
| PUT | /api/egifts/{publicId} | ADMIN |
| GET | /api/payment-methods | Authenticated |
| GET | /api/egifts/{publicId}/quote | Authenticated |
| POST | /api/orders/checkout | CUSTOMER |
| POST | /api/orders/{publicId}/pay | CUSTOMER |
| GET | /api/orders/history | CUSTOMER |
| POST | /api/ticket-batches | ADMIN |
| GET | /api/tickets | Authenticated, owner phone |
| GET | /api/tickets/{publicId} | Authenticated, owner phone |
| GET | /api/tickets/{publicId}/qr | Authenticated, owner phone |
| POST | /api/merchant/promo-codes/verify | MERCHANT |
| POST | /api/merchant/promo-codes/redeem | MERCHANT |

## 14. Errors and debugging

| HTTP status | Typical meaning |
| --- | --- |
| 400 | Invalid input or validation failure |
| 401 | Missing, invalid or expired authentication |
| 403 | Authenticated caller lacks permission |
| 404 | Route or requested resource not found |
| 405 | HTTP method is unsupported |
| 409 | Conflict such as stock, duplicate key or used ticket |
| 415 | Unsupported media type |
| 500 | Server failure |

`ApiErrors.Validation` formats model validation messages with camelCase field names. Status-code pages handle empty authentication and routing errors. `ApiExceptionHandler` logs exceptions with the trace ID returned to the client and hides exception details in the response. A `BadHttpRequestException` retains its HTTP status.

When debugging, place a breakpoint in the controller, then the service, then inspect the EF query and database row. Check the token role and expiry when receiving 401 or 403. Use the server error trace ID to find the exception in logs. Inspect the response `data` field for IDs and tokens.

## 15. Practice the complete flow

1. Register three local accounts. Promote one to ADMIN and one to MERCHANT, then log in to each.
2. As admin, create an eGift with sufficient stock. Copy its public ID.
3. As customer, list payment methods, request a quote and create a SELF order.
4. Pay the order and inspect `orders`, `egifts` and `tickets` in Workbench.
5. Retrieve the customer's tickets and QR. Verify and redeem a promo code using the merchant token.
6. Repeat redemption and observe 409. Repeat payment and confirm no duplicate tickets.
7. Create a gift order for a different phone and verify ownership from that account.
8. As admin, issue a 1,000-ticket batch and query its saved ticket count.
9. Try an expired or missing token and a wrong role to observe 401 and 403.

Useful read-only queries follow.

```sql
USE egift_dev;
SELECT id, phone, role FROM users;
SELECT id, title, quantity, sold, status FROM egifts;
SELECT id, public_id, quantity, status, total_amount FROM orders;
SELECT status, COUNT(*) FROM tickets GROUP BY status;
SELECT b.public_id, b.total, COUNT(t.id) AS saved_tickets
FROM ticket_batches b
LEFT JOIN tickets t ON t.batch_id = b.id
GROUP BY b.id, b.public_id, b.total;
```

## 16. Reading order for the source

1. `Program.cs` for startup and security.
2. `AuthController.cs` and `AuthService.cs` for a small request flow.
3. `ApiControllerBase.cs` and `Responses/` for response handling.
4. `AppDbContext.cs` and `Data/Configurations/` for persistence.
5. `OrderService.cs` for checkout, transactions and payment.
6. `TicketBatchService.cs`, `TicketService.cs` and `MerchantPromoService.cs` for issuance and redemption.

The HTTP examples in `EGift.Api/EGift.Api.http` provide a starting point for trying routes from an IDE. Use local test accounts and protect tokens when sharing output.
