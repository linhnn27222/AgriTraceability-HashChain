using AgriTraceability.Application.DTOs;

namespace AgriTraceability.Application.Interfaces;

public interface IAccountManagementService
{
    Task<AccountCreationResult> CreateAsync(
        CreateAccountCommand command,
        long grantedBy,
        CancellationToken cancellationToken);
}
