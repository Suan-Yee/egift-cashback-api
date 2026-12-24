using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace EGift.Api.Data;

public sealed class DatabaseInitializer(AppDbContext db, IConfiguration configuration, ILogger<DatabaseInitializer> logger)
{
    public async Task InitializeAsync(bool allowBootstrap, CancellationToken ct = default)
    {
        var settings = new MySqlConnectionStringBuilder(configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is required."));
        var database = settings.Database;
        if (string.IsNullOrWhiteSpace(database))
            throw new InvalidOperationException("ConnectionStrings:Default must include a database name.");
        if (!allowBootstrap)
        {
            await using var existingConnection = new MySqlConnection(settings.ConnectionString);
            await existingConnection.OpenAsync(ct);
            await ValidateSchema(existingConnection, ct);
            return;
        }

        settings.Remove("Database");
        var path = Path.Combine(AppContext.BaseDirectory, "egift_schema.sql");
        if (!File.Exists(path)) throw new InvalidOperationException("egift_schema.sql is missing from the application output.");
        var sql = await File.ReadAllTextAsync(path, ct);
        var expected = db.Model.GetRelationalModel().Tables.Select(table => table.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var lockName = "egift-init:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(database)))[..48];
        try
        {
            await using var connection = new MySqlConnection(settings.ConnectionString);
            await connection.OpenAsync(ct);
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT GET_LOCK(@name, 30)";
            command.Parameters.AddWithValue("@name", lockName);
            var acquired = await command.ExecuteScalarAsync(ct);
            if (acquired is null || acquired is DBNull || Convert.ToInt32(acquired) != 1)
                throw new InvalidOperationException("Could not acquire the MySQL database initialization lock. Retry after the other instance finishes.");
            try
            {
                command.Parameters.Clear();
                try
                {
                    connection.ChangeDatabase(database);
                }
                catch (MySqlException ex) when (ex.Number == 1049)
                {
                    var quoted = "`" + database.Replace("`", "``", StringComparison.Ordinal) + "`";
                    command.CommandText = $"CREATE DATABASE IF NOT EXISTS {quoted} CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci";
                    await command.ExecuteNonQueryAsync(ct);
                    connection.ChangeDatabase(database);
                }
                command.CommandText = "SELECT TABLE_NAME FROM information_schema.TABLES WHERE TABLE_SCHEMA = @schema AND TABLE_TYPE = 'BASE TABLE'";
                command.Parameters.AddWithValue("@schema", database);
                var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var reader = await command.ExecuteReaderAsync(ct))
                    while (await reader.ReadAsync(ct)) existing.Add(reader.GetString(0));

                if (expected.IsSubsetOf(existing))
                {
                    await ValidateSchema(connection, ct);
                    logger.LogInformation("The existing eGift database matches the required schema.");
                    return;
                }
                if (existing.Count != 0)
                    throw IncompatibleSchema($"Missing tables: {string.Join(", ", expected.Except(existing, StringComparer.OrdinalIgnoreCase).Order())}.");

                var script = new MySqlScript(connection, sql);
                script.Execute();
                await ValidateSchema(connection, ct);
                logger.LogInformation("The eGift database schema was created.");
            }
            finally
            {
                try
                {
                    command.Parameters.Clear();
                    command.CommandText = "SELECT RELEASE_LOCK(@name)";
                    command.Parameters.AddWithValue("@name", lockName);
                    await command.ExecuteScalarAsync(CancellationToken.None);
                }
                catch (MySqlException ex)
                {
                    logger.LogWarning(ex, "Could not release the database initialization lock normally.");
                    MySqlConnection.ClearPool(connection);
                }
            }
        }
        catch (MySqlException ex) when (ex.Number is 1044 or 1045 or 1142 or 1227)
        {
            throw new InvalidOperationException("MySQL denied access. Check ConnectionStrings:Default credentials and grant the account permission to create and use the eGift database and tables.", ex);
        }
        catch (MySqlException ex) when (ex.Number is 0 or 1042 or 2002 or 2003 or 2005 or 2006 or 2013)
        {
            throw new InvalidOperationException("Cannot connect to MySQL. Start MySQL or Docker Compose and check the host and port in ConnectionStrings:Default.", ex);
        }
        catch (MySqlException ex)
        {
            throw new InvalidOperationException("MySQL could not initialize the eGift schema. Check the server version and permissions. If creation was interrupted, inspect the database before retrying.", ex);
        }
    }

    private async Task ValidateSchema(MySqlConnection connection, CancellationToken ct)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT TABLE_NAME, COLUMN_NAME,
                   IS_NULLABLE = 'NO' AND COLUMN_DEFAULT IS NULL AND EXTRA = '', CHARACTER_MAXIMUM_LENGTH
            FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE()
            """;
        var tables = db.Model.GetRelationalModel().Tables.ToDictionary(table => table.Name,
            table => table.Columns.Select(column => column.Name).ToHashSet(StringComparer.OrdinalIgnoreCase),
            StringComparer.OrdinalIgnoreCase);
        using (var reader = await command.ExecuteReaderAsync(ct))
        {
            while (await reader.ReadAsync(ct))
            {
                var table = reader.GetString(0);
                var column = reader.GetString(1);
                if (!tables.TryGetValue(table, out var missingColumns)) continue;
                if (!missingColumns.Remove(column) && reader.GetBoolean(2))
                    throw IncompatibleSchema($"{table}.{column} requires a value this build does not write.");
                if (column is "phone" or "owner_phone" or "buyer_phone" or "recipient_phone" &&
                    (reader.IsDBNull(3) || reader.GetInt64(3) < 16))
                    throw IncompatibleSchema($"{table}.{column} must support 16 characters.");
            }
        }
        foreach (var (table, missingColumns) in tables)
        {
            if (missingColumns.Count > 0)
                throw IncompatibleSchema($"Missing columns in {table}: {string.Join(", ", missingColumns.Order())}.");
        }

        command.CommandText = """
            SELECT CONCAT(TABLE_NAME, '.', INDEX_NAME, ':', NON_UNIQUE, ':',
                          GROUP_CONCAT(COLUMN_NAME ORDER BY SEQ_IN_INDEX))
            FROM information_schema.STATISTICS WHERE TABLE_SCHEMA = DATABASE()
            GROUP BY TABLE_NAME, INDEX_NAME, NON_UNIQUE
            UNION ALL
            SELECT CONCAT(TABLE_NAME, '.', CONSTRAINT_NAME)
            FROM information_schema.TABLE_CONSTRAINTS
            WHERE TABLE_SCHEMA = DATABASE() AND CONSTRAINT_TYPE IN ('CHECK', 'FOREIGN KEY') AND ENFORCED = 'YES'
            """;
        var required = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "users.phone:0:phone", "egifts.uq_egifts_card_no:0:card_no", "egifts.ck_egifts_sold",
            "egifts.ix_egifts_status_expiry:1:status,expiry_date", "orders.ix_orders_user_created:1:user_id,created_at",
            "orders.uq_orders_user_idem:0:user_id,idempotency_key",
            "ticket_batches.uq_batches_idem:0:created_by,idempotency_key",
            "tickets.uq_tickets_promo:0:promo_lookup", "tickets.uq_tickets_card_no:0:card_no",
            "tickets.ix_tickets_owner:1:owner_phone,status", "tickets.ix_tickets_order:1:order_id", "tickets.ck_t_source",
            "refresh_tokens.ix_rt_replaced_by:1:replaced_by_id", "refresh_tokens.uq_rt_hash:0:token_hash"
        };
        using (var reader = await command.ExecuteReaderAsync(ct))
        {
            while (await reader.ReadAsync(ct)) required.Remove(reader.GetString(0));
        }
        if (required.Count > 0)
            throw IncompatibleSchema($"Missing indexes or constraints: {string.Join(", ", required.Order())}.");

        command.CommandText = "SELECT COUNT(*) FROM payment_methods WHERE code IN ('KBZPAY', 'OTHER')";
        if (Convert.ToInt32(await command.ExecuteScalarAsync(ct)) != 2)
            throw IncompatibleSchema("The KBZPAY and OTHER payment method rows are missing or incomplete.");
    }

    private static InvalidOperationException IncompatibleSchema(string reason) =>
        new($"Incompatible eGift database. {reason} Apply the pending scripts from EGift.Api/Sql after backing up the database, or initialize an empty database.");
}
