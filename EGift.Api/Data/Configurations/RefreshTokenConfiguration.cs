using EGift.Api.Models;
using EGift.Api.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EGift.Api.Data.Configurations;

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> token)
    {
        token.ToTable("refresh_tokens");
        token.HasKey(x => x.Id);
        token.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        token.Property(x => x.UserId).HasColumnName("user_id");
        token.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        token.Property(x => x.TokenHash).HasColumnName("token_hash").HasColumnType("binary(32)").IsRequired();
        token.HasIndex(x => x.TokenHash).IsUnique();
        token.Property(x => x.ExpiresAt).HasColumnName("expires_at").HasColumnType("datetime(6)");
        token.Property(x => x.RevokedAt).HasColumnName("revoked_at").HasColumnType("datetime(6)");
        token.Property(x => x.ReplacedById).HasColumnName("replaced_by_id");
        token.HasIndex(x => x.ReplacedById).HasDatabaseName("ix_rt_replaced_by");
        token.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(6)");
    }
}

