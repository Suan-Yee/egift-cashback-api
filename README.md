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

Register a local account with a phone number in international format, such as `+12025550123`. For a demo account on a disposable local database, use MySQL to promote that account and mark its phone verified.

```sql
UPDATE users
SET role = 'ADMIN', phone_verified_at = UTC_TIMESTAMP(6)
WHERE phone = '+12025550123';
```

Log in after updating the role and send the returned access token as an `Authorization: Bearer` header. Use `POST /api/egifts` to create a gift with at least 1,000 units. Use its public ID in `GET /api/egifts/{publicId}/quote?method=KBZPAY&quantity=1` and in the following request body for `POST /api/ticket-batches`.

```json
{
  "egiftPublicId": "<public ID returned by gift creation>",
  "idempotencyKey": "demo-1000",
  "recipients": [{ "phone": "+12025550123", "quantity": 1000 }]
}
```

Use `GET /api/tickets` to read the issued tickets and `GET /api/tickets/{publicId}/qr` to retrieve a PNG.

