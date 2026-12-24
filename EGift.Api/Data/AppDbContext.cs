using EGift.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EGift.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Egift> Egifts => Set<Egift>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketBatch> TicketBatches => Set<TicketBatch>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateOnly>()
            .HaveConversion<MySqlDateConverter>()
            .HaveColumnType("date");
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
    private sealed class MySqlDateConverter() : ValueConverter<DateOnly, DateTime>(
        date => date.ToDateTime(TimeOnly.MinValue),
        value => DateOnly.FromDateTime(value));

    private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value,
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
