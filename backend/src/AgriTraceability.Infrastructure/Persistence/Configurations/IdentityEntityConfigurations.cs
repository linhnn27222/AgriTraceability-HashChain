using AgriTraceability.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgriTraceability.Infrastructure.Persistence.Configurations;

internal sealed class OrganizationConfiguration : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> builder)
    {
        builder.ToTable("Organization", table =>
            table.HasCheckConstraint(
                "CK_Organization_Status",
                "[Status] IN ('ACTIVE', 'INACTIVE', 'SUSPENDED')"));
        builder.HasKey(entity => entity.OrganizationId);
        builder.Property(entity => entity.OrganizationCode).HasMaxLength(50).IsRequired();
        builder.Property(entity => entity.OrganizationName).HasMaxLength(255).IsRequired();
        builder.Property(entity => entity.OrganizationType).HasMaxLength(50).IsRequired();
        builder.Property(entity => entity.AddressText).HasMaxLength(500);
        builder.Property(entity => entity.ContactInfo).HasMaxLength(255);
        builder.Property(entity => entity.Status).HasMaxLength(30).HasDefaultValue("ACTIVE");
        builder.Property(entity => entity.CreatedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(entity => entity.UpdatedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(entity => entity.OrganizationCode).IsUnique();
        builder.HasIndex(entity => entity.OrganizationName);
        builder.HasIndex(entity => entity.Status);
    }
}

internal sealed class UserAccountConfiguration : IEntityTypeConfiguration<UserAccount>
{
    public void Configure(EntityTypeBuilder<UserAccount> builder)
    {
        builder.ToTable("UserAccount", table =>
            table.HasCheckConstraint(
                "CK_UserAccount_Status",
                "[Status] IN ('ACTIVE', 'INACTIVE', 'LOCKED')"));
        builder.HasKey(entity => entity.UserId);
        builder.Property(entity => entity.Email).HasMaxLength(255).IsRequired();
        builder.Property(entity => entity.Username).HasMaxLength(100);
        builder.Property(entity => entity.FullName).HasMaxLength(255).IsRequired();
        builder.Property(entity => entity.PasswordHash).HasMaxLength(255).IsRequired();
        builder.Property(entity => entity.Status).HasMaxLength(30).HasDefaultValue("ACTIVE");
        builder.Property(entity => entity.LastLoginAt).HasColumnType("datetime2(3)");
        builder.Property(entity => entity.CreatedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(entity => entity.UpdatedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(entity => entity.Email).IsUnique();
        builder.HasIndex(entity => entity.Username).IsUnique();
        builder.HasIndex(entity => entity.Status);
    }
}

internal sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Role", table =>
            table.HasCheckConstraint(
                "CK_Role_RoleName",
                "[RoleName] IN ('Administrator', 'Producer', 'Processor', 'Distributor', 'Retailer', 'Consumer')"));
        builder.HasKey(entity => entity.RoleId);
        builder.Property(entity => entity.RoleName).HasMaxLength(50).IsRequired();
        builder.Property(entity => entity.Description).HasMaxLength(500);
        builder.Property(entity => entity.IsSystemRole).HasDefaultValue(false);
        builder.Property(entity => entity.IsActive).HasDefaultValue(true);
        builder.HasIndex(entity => entity.RoleName).IsUnique();
        builder.HasIndex(entity => entity.IsActive);
        builder.HasData(
            new Role
            {
                RoleId = 1,
                RoleName = "Administrator",
                Description = "Manages accounts and system data within the assigned organization.",
                IsSystemRole = true,
                IsActive = true
            },
            new Role
            {
                RoleId = 2,
                RoleName = "Producer",
                Description = "Manages production activities within the assigned organization.",
                IsSystemRole = true,
                IsActive = true
            },
            new Role
            {
                RoleId = 3,
                RoleName = "Processor",
                Description = "Manages processing activities within the assigned organization.",
                IsSystemRole = true,
                IsActive = true
            },
            new Role
            {
                RoleId = 4,
                RoleName = "Distributor",
                Description = "Manages distribution activities within the assigned organization.",
                IsSystemRole = true,
                IsActive = true
            },
            new Role
            {
                RoleId = 5,
                RoleName = "Retailer",
                Description = "Manages retail activities within the assigned organization.",
                IsSystemRole = true,
                IsActive = true
            },
            new Role
            {
                RoleId = 6,
                RoleName = "Consumer",
                Description = "Can access public traceability information without signing in.",
                IsSystemRole = true,
                IsActive = true
            });
    }
}

internal sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("Permission");
        builder.HasKey(entity => entity.PermissionId);
        builder.Property(entity => entity.PermissionCode).HasMaxLength(100).IsRequired();
        builder.Property(entity => entity.PermissionName).HasMaxLength(255).IsRequired();
        builder.Property(entity => entity.Description).HasMaxLength(500);
        builder.HasIndex(entity => entity.PermissionCode).IsUnique();
    }
}

internal sealed class OrganizationMemberConfiguration : IEntityTypeConfiguration<OrganizationMember>
{
    public void Configure(EntityTypeBuilder<OrganizationMember> builder)
    {
        builder.ToTable("OrganizationMember", table =>
            table.HasCheckConstraint(
                "CK_OrganizationMember_MemberStatus",
                "[MemberStatus] IN ('ACTIVE', 'INACTIVE')"));
        builder.HasKey(entity => entity.OrganizationMemberId);
        builder.Property(entity => entity.MemberStatus).HasMaxLength(30).HasDefaultValue("ACTIVE");
        builder.Property(entity => entity.JoinedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(entity => new { entity.OrganizationId, entity.UserId }).IsUnique();
        builder.HasOne<Organization>().WithMany().HasForeignKey(entity => entity.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class UserOrganizationRoleConfiguration : IEntityTypeConfiguration<UserOrganizationRole>
{
    public void Configure(EntityTypeBuilder<UserOrganizationRole> builder)
    {
        builder.ToTable("UserOrganizationRole");
        builder.HasKey(entity => entity.UserOrganizationRoleId);
        builder.Property(entity => entity.IsActive).HasDefaultValue(true);
        builder.Property(entity => entity.GrantedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(entity => new { entity.OrganizationId, entity.UserId, entity.RoleId }).IsUnique();
        builder.HasOne<Organization>().WithMany().HasForeignKey(entity => entity.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Role>().WithMany().HasForeignKey(entity => entity.RoleId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.GrantedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.ToTable("RolePermission");
        builder.HasKey(entity => new { entity.RoleId, entity.PermissionId });
        builder.HasOne<Role>().WithMany().HasForeignKey(entity => entity.RoleId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Permission>().WithMany().HasForeignKey(entity => entity.PermissionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshToken", table =>
            table.HasCheckConstraint("CK_RefreshToken_ExpiresAt", "[ExpiresAt] > [IssuedAt]"));
        builder.HasKey(entity => entity.RefreshTokenId);
        builder.Property(entity => entity.TokenHash).HasMaxLength(255).IsRequired();
        builder.Property(entity => entity.IssuedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(entity => entity.ExpiresAt).HasColumnType("datetime2(3)");
        builder.Property(entity => entity.RevokedAt).HasColumnType("datetime2(3)");
        builder.HasIndex(entity => entity.TokenHash).IsUnique();
        builder.HasIndex(entity => entity.UserId);
        builder.HasIndex(entity => entity.ExpiresAt);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<RefreshToken>().WithMany().HasForeignKey(entity => entity.ReplacedByTokenId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
