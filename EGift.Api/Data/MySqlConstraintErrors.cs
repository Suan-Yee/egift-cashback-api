using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace EGift.Api.Data;

internal static class MySqlConstraintErrors
{
    internal static bool IsDuplicateKey(this DbUpdateException exception, string key) =>
        exception.InnerException is MySqlException { Number: 1062 } mysql &&
        (mysql.Message.EndsWith($"'{key}'", StringComparison.Ordinal) ||
         mysql.Message.EndsWith($".{key}'", StringComparison.Ordinal));

    internal static bool IsTicketCollision(this DbUpdateException exception) =>
        exception.IsDuplicateKey("uq_tickets_card_no") || exception.IsDuplicateKey("uq_tickets_promo") ||
        exception.IsDuplicateKey("uq_tickets_public_id");

    internal static bool IsDuplicatePhone(this DbUpdateException exception) => exception.IsDuplicateKey("phone");
}
