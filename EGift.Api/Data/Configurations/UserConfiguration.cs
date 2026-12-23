using EGift.Api.Models;
using EGift.Api.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EGift.Api.Data.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> user)
    {
        user.ToTable("users");
        user.HasKey(x => x.Id);
        user.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        user.Property(x => x.PublicId).HasColumnName("public_id").HasMaxLength(36).IsRequired();
        user.HasIndex(x => x.PublicId).IsUnique();
        user.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(16).IsRequired();
        user.HasIndex(x => x.Phone).IsUnique();
        user.Property(x => x.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
        user.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(255).IsRequired();
        user.Property(x => x.Role).HasColumnName("role").HasConversion<UpperSnakeCaseEnumConverter<UserRole>>().HasMaxLength(20).IsRequired();
        user.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(6)");
        user.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime(6)");
    }
}

