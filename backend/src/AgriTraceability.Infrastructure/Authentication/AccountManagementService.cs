using AgriTraceability.Application.DTOs;
using AgriTraceability.Application.Interfaces;
using AgriTraceability.Domain.Entities;
using AgriTraceability.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AgriTraceability.Infrastructure.Authentication;

public sealed class AccountManagementService(
    ApplicationDbContext context,
    IPasswordHasher<UserAccount> passwordHasher,
    IAccessControlService accessControlService) : IAccountManagementService
{
    public async Task<AccountCreationResult> CreateAsync(
        CreateAccountCommand command,
        long grantedBy,
        CancellationToken cancellationToken)
    {
        if (!await accessControlService.HasOrganizationRoleAsync(
                grantedBy,
                command.OrganizationId,
                "Administrator",
                cancellationToken))
        {
            return new AccountCreationResult(AccountCreationStatus.NotAuthorized, null);
        }

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var organization = await context.Organizations.SingleOrDefaultAsync(
            item => item.OrganizationId == command.OrganizationId && item.Status == "ACTIVE",
            cancellationToken);
        if (organization is null)
        {
            return new AccountCreationResult(AccountCreationStatus.OrganizationUnavailable, null);
        }

        var email = command.Email.Trim().ToLowerInvariant();
        var username = string.IsNullOrWhiteSpace(command.Username)
            ? null
            : command.Username.Trim();

        if (await context.UserAccounts.AnyAsync(
                account => account.Email.ToLower() == email,
                cancellationToken))
        {
            return new AccountCreationResult(AccountCreationStatus.DuplicateEmail, null);
        }

        if (username is not null &&
            await context.UserAccounts.AnyAsync(
                account => account.Username != null &&
                           account.Username.ToLower() == username.ToLower(),
                cancellationToken))
        {
            return new AccountCreationResult(AccountCreationStatus.DuplicateUsername, null);
        }

        var roleIds = command.RoleIds.Distinct().ToArray();
        var roles = await context.Roles
            .Where(role => roleIds.Contains(role.RoleId) && role.IsActive)
            .ToListAsync(cancellationToken);
        if (roleIds.Length == 0 || roles.Count != roleIds.Length)
        {
            return new AccountCreationResult(AccountCreationStatus.InvalidRoles, null);
        }

        var now = DateTime.UtcNow;
        var user = new UserAccount
        {
            Email = email,
            Username = username,
            FullName = command.FullName.Trim(),
            Status = "ACTIVE",
            CreatedAt = now,
            UpdatedAt = now
        };
        user.PasswordHash = passwordHasher.HashPassword(user, command.InitialPassword);

        context.UserAccounts.Add(user);
        await context.SaveChangesAsync(cancellationToken);

        context.OrganizationMembers.Add(new OrganizationMember
        {
            OrganizationId = organization.OrganizationId,
            UserId = user.UserId,
            MemberStatus = "ACTIVE",
            JoinedAt = now
        });

        foreach (var role in roles)
        {
            context.UserOrganizationRoles.Add(new UserOrganizationRole
            {
                OrganizationId = organization.OrganizationId,
                UserId = user.UserId,
                RoleId = role.RoleId,
                IsActive = true,
                GrantedBy = grantedBy,
                GrantedAt = now
            });
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new AccountCreationResult(
            AccountCreationStatus.Created,
            new AccountSummaryDto(
                user.UserId,
                user.Email,
                user.Username,
                user.FullName,
                user.Status,
                organization.OrganizationId,
                organization.OrganizationName,
                roles.Select(role => role.RoleName)
                    .OrderBy(name => name, StringComparer.Ordinal)
                    .ToArray()));
    }
}
