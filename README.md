# EGift API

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

Set the API connection string in local .NET User Secrets.

```powershell
$password = Get-Content -Raw .egift-docker/mysql-app-password
$connection = "Server=127.0.0.1;Port=3308;Database=egift_dev;User ID=egift_app;Password=$password"
@{ 'ConnectionStrings:Default' = $connection } | ConvertTo-Json -Compress |
    dotnet user-secrets set --project EGift.Api
Remove-Variable password, connection
```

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

Start the API on the host after the database is running:

```powershell
dotnet dev-certs https --trust
dotnet run --project EGift.Api --launch-profile https
```

The [OpenAPI document](https://localhost:8080/openapi/v1.json) is available in development.

To move to another machine with your data, transfer a MySQL dump and the existing promo keys securely, then restore the dump into that machine's Docker database. The Compose file and schema can initialize a new database on their own.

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

Use `GET /api/tickets` to read the issued tickets under `data`. Call `GET /api/tickets/{publicId}` as the owner to retrieve the promo code. A successful `GET /api/tickets/{publicId}/qr` returns an `image/png` file.

## Assumptions

- Phone numbers must use a valid international country code and number format, such as +959421234567. Registration, login, gift checkout and batch issuance validate numbers using libphonenumber. There is no OTP ownership verification.
- The payment method is chosen at checkout. Payment is simulated.

## Future payment endpoint

In one `ReadCommitted` transaction, update eGift stock atomically first. Then check buy limits by summing the quantity from `PAID` orders before marking the order `PAID` and creating its tickets. Commit only when every step succeeds.

