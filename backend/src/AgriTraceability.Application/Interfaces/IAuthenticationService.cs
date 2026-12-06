using AgriTraceability.Application.DTOs;

namespace AgriTraceability.Application.Interfaces;

public interface IAuthenticationService
{
    Task<LoginResult?> LoginAsync(
        string login,
        string password,
        CancellationToken cancellationToken);

    Task<RefreshResult?> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken);

    Task<bool> LogoutAsync(
        long userId,
        long sessionId,
        string refreshToken,
        CancellationToken cancellationToken);

    Task<bool> IsSessionActiveAsync(
        long userId,
        long sessionId,
        CancellationToken cancellationToken);
}
