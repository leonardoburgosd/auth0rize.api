using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;

namespace Auth0rize.Application.Interfaces;

public interface ITransferService
{
    Task<TransferResponse> CreateAsync(CreateTransferRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task<TransferResponse> ConfirmByOwnerAsync(AcceptTransferRequest request, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task<TransferResponse> ConfirmByTargetAsync(AcceptTransferRequest request, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task<TransferResponse> CompleteAsync(Guid transferId, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task<TransferResponse> CancelAsync(Guid transferId, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TransferResponse>> GetPendingAsync(long userId, CancellationToken cancellationToken = default);
    Task<TransferResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
