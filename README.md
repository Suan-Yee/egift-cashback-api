# EGift API

An ASP.NET Core coding assessment for eGift management, SELF and GIFT checkout, bulk ticket issuance, and merchant redemption. See the [project components overview](docs/project-components.md) for the architecture and business workflows.

## Repository layout

| Path | Contents |
| --- | --- |
| `EGift.Api/` | ASP.NET Core API, EF Core mappings, and MySQL schema and upgrade scripts |
| `DB/` | [Workbench model](DB/egift.mwb), [ERD](DB/egift.png), and [assessment database backup](DB/egift-assessment.sql) |
| `postman/` | Runnable collection and local environment template |
| `docs/` | Project components overview and OpenAPI JSON export |

## Run the current API locally

Use the .NET 11 SDK and MySQL 8. The project currently uses the MySQL EF Core 11 preview provider.

### MySQL in Docker

Open Docker Desktop and run the following from the repository root in PowerShell 7. The password files are needed on the first run.

```powershell
New-Item -ItemType Directory -Force .egift-docker | Out-Null
foreach ($file in 'mysql-root-password', 'mysql-app-password') {
    $path = Join-Path (Resolve-Path .egift-docker).Path $file
    if (!(Test-Path -LiteralPath $path)) {
        $password = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(24))
        [IO.File]::WriteAllText($path, $password)
    }
}
docker compose up -d --wait
```

Compose publishes MySQL on `127.0.0.1:3308`. The Docker volume `egift_mysql_data` keeps the database across container restarts and recreation. On a fresh volume, MySQL creates `egift_dev` and runs [the schema script](EGift.Api/egift_schema.sql). Use `docker compose stop` to stop the database and `docker compose up -d --wait` to start it again. Keep the volume and the local password files to reuse the same database.

Schema edits apply only when MySQL initializes an empty volume. To reset a disposable development database, back up any data you need and run:

```powershell
docker compose down --volumes
docker compose up -d --wait
```

This deletes the `egift_mysql_data` volume and all its contents, including users, eGifts, orders, tickets, and refresh sessions. MySQL initializes the new volume from the current schema.

In MySQL Workbench, use hostname `127.0.0.1`, port `3308`, username `egift_app`, and schema `egift_dev`. Copy the application password to your clipboard:

```powershell
Get-Content -Raw .egift-docker/mysql-app-password | Set-Clipboard
```

In Development, the API automatically uses `127.0.0.1:3308`, `egift_dev`, `egift_app`, and the local Compose password file when `ConnectionStrings:Default` is unset. An explicitly configured connection string takes precedence. To use another MySQL server, set it in local .NET User Secrets.

```powershell
$password = Get-Content -Raw .egift-docker/mysql-app-password
$connection = "Server=127.0.0.1;Port=3308;Database=egift_dev;User ID=egift_app;Password=$password"
@{ 'ConnectionStrings:Default' = $connection } | ConvertTo-Json -Compress |
    dotnet user-secrets set --project EGift.Api
Remove-Variable password, connection
```

In Development the API creates a missing database and initializes an empty one from `egift_schema.sql`. For existing databases, startup checks the mapped columns, required indexes and constraints, and payment-method seeds. Apply any pending upgrades with the schema-owner account, including [SimplifyTicketBatches.sql](EGift.Api/Sql/SimplifyTicketBatches.sql) if `ticket_batches` still has the original `recipients_json` column.

On a fresh API setup, generate token and promo keys once. When restoring a database with issued tickets, use its existing promo keys to preserve access to those codes.

```powershell
@{
    'Jwt:Issuer' = 'EGift.Api'
    'Jwt:Audience' = 'EGift.Local'
    'Jwt:SigningKey' = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
    'Promo:LookupKey' = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
    'Promo:EncryptionKey' = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
} | ConvertTo-Json -Compress | dotnet user-secrets set --project EGift.Api
```

### Seed the demo accounts

Set the admin and merchant details before starting the API. The phone numbers below match the Postman environment. Enter local passwords when prompted and use the same values in Postman.

```powershell
@{
    'Seed:Admin:Name' = 'Assessment Admin'
    'Seed:Admin:Phone' = '+959421234567'
    'Seed:Admin:Password' = (Read-Host 'Admin demo password' -MaskInput)
    'Seed:Merchant:Name' = 'Assessment Merchant'
    'Seed:Merchant:Phone' = '+959421234568'
    'Seed:Merchant:Password' = (Read-Host 'Merchant demo password' -MaskInput)
} | ConvertTo-Json -Compress | dotnet user-secrets set --project EGift.Api
```

Startup creates a demo account for each role that has no account yet. If the database already has an admin or merchant, use the existing account and update its phone number and password in Postman to match. Demo passwords must be 8–128 characters.

### Start the API

Enable the assessment payment simulation and start the HTTPS profile:

```powershell
dotnet dev-certs https --trust
dotnet user-secrets set Assessment:SimulatePayments true --project EGift.Api
dotnet run --project EGift.Api --launch-profile https
```

The [live OpenAPI document](https://localhost:8080/openapi/v1.json) is available in Development. A generated [OpenAPI JSON export](docs/openapi.json) is included for offline review or import. Use the access token from login as a Bearer token on protected routes. Refresh and logout use the secure refresh cookie over HTTPS.

### Test with Postman

1. Import the [Postman collection](postman/EGift.postman_collection.json) and [local environment](postman/EGift.Local.postman_environment.json), then select **EGift Local HTTPS**.
2. Fill in `adminPassword`, `merchantPassword`, and `customerPassword` in the Postman environment. Use the configured passwords for admin and merchant and choose a local password for the sample customer. The collection creates the customer on the first run and reuses the account on later runs. Keep Postman's cookie jar enabled for refresh and logout.
3. Select **Run collection** and keep the default request order. The collection exercises all 19 application endpoints and the development OpenAPI endpoint. It pays the SELF and GIFT orders separately, issues 1,000 tickets, and checks redemption before deactivating the eGift and logging out.

Resend the same checkout or batch request to see an idempotent replay. Clear its matching key to start another order or batch for the same eGift. A new eGift created by the collection clears the saved keys automatically. The exported environment contains sample phone numbers and blank credentials.

### Restore the assessment database

[DB/egift-assessment.sql](DB/egift-assessment.sql) is a MySQL dump with the seven application tables and the `KBZPAY` and `OTHER` seed rows. Import it into an empty database in MySQL Workbench or with the `mysql` client. The Docker setup already initializes a fresh volume from the equivalent schema, so a standard Docker setup can proceed directly to Postman. Configure the local secrets and seed accounts above for either setup.

## Exercise the current endpoints

Register a local account with a phone number in international format, such as `+12025550123`. For a demo account on a disposable local database, use MySQL to promote that account.

```sql
UPDATE users
SET role = 'ADMIN'
WHERE phone = '+12025550123';
```

Successful JSON responses contain `success`, `message`, `data`, and a UTC `timestamp`. Error responses contain `success`, `code` and `message`. Validation failures also include `errors` with field messages. Server errors include `traceId` for log correlation. The HTTP status is available in the HTTP response.

Login and refresh return `data.accessToken` and `data.expiresIn`. The refresh token is set in the `__Secure-egift-refresh` cookie with HttpOnly, Secure and SameSite=Strict. Call `POST /api/auth/refresh` without a body over HTTPS. The client must send the cookie. Successful refresh rotates it.

Log in after updating the role and send `data.accessToken` as an `Authorization: Bearer` header. Use `POST /api/egifts` to create a gift with at least 1,000 units. Use `data.publicId` from the response in `GET /api/egifts/{publicId}/quote?method=KBZPAY&quantity=1` and in the following request body for `POST /api/ticket-batches`.

```json
{
  "egiftPublicId": "<public ID returned by gift creation>",
  "idempotencyKey": "demo-1000",
  "recipients": [{ "phone": "+12025550123", "quantity": 1000 }]
}
```

Use the signed-in recipient account to list tickets at `GET /api/tickets`, get a promo code at `GET /api/tickets/{publicId}`, and fetch its PNG at `GET /api/tickets/{publicId}/qr`. The recipient can register after issuance.

## Assessment scope

- For this coding assessment, the API intentionally omits phone ownership verification. Registration validates international phone format, and ticket access matches the signed-in account's phone to the ticket's recipient phone.
- Checkout selects a payment method and applies its discount. `POST /api/orders/{publicId}/pay` demonstrates stock updates, purchase limits, and ticket issuance in a single transaction using simulated payment. The simulation requires explicit opt-in and runs only in Development.

