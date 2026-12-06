using AgriTraceability.Application.DTOs;

namespace AgriTraceability.Application.Interfaces;

public interface IPublicTraceService
{
    Task<PublicTraceResponse?> GetByPublicCodeAsync(
        string publicCode,
        CancellationToken cancellationToken);
}
