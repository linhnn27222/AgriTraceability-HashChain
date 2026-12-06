using AgriTraceability.Application.Common;
using AgriTraceability.Application.DTOs;

namespace AgriTraceability.Application.Interfaces;

public interface IRecallService
{
    Task<OperationResult<RecallCreationResponse>> CreateAsync(
        long actorId,
        CreateRecallRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken);
}
