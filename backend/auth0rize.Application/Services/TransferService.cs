using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Auth0rize.Application.Mapping;
using Auth0rize.Domain.Entities;
using Auth0rize.Domain.Enums;
using Auth0rize.Domain.Exceptions;
using Auth0rize.Infrastructure.Audit;
using Auth0rize.Infrastructure.Data;
using Auth0rize.Infrastructure.Data.Queries;
using Dapper;

namespace Auth0rize.Application.Services;

public sealed class TransferService : ITransferService
{
    private readonly IPostgresConnectionFactory _db;
    private readonly IAuditService _auditService;

    public TransferService(IPostgresConnectionFactory db, IAuditService auditService)
    {
        _db = db;
        _auditService = auditService;
    }

    public async Task<TransferResponse> CreateAsync(CreateTransferRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        using var t = c.BeginTransaction();
        try
        {
            var fromUser = await c.QuerySingleOrDefaultAsync(UserQueries.GetById, new { Id = request.FromUserId }, t);
            if (fromUser is null) throw new NotFoundException("User", request.FromUserId);
            if (request.FromUserId != performedByUserId)
                throw new ForbiddenException("Only the current user can initiate a transfer from their own account.");
            if (!(bool)fromUser.IsSystemOwner) throw new ForbiddenException("Only the system owner can initiate a transfer.");

            var toUser = await c.QuerySingleOrDefaultAsync(UserQueries.GetById, new { Id = request.ToUserId }, t);
            if (toUser is null) throw new NotFoundException("User", request.ToUserId);
            if (request.FromUserId == request.ToUserId) throw new ForbiddenException("Cannot transfer to yourself.");

            await c.ExecuteAsync(TransferQueries.ExpireStaleTransfers, transaction: t);

            if (await c.ExecuteScalarAsync<bool>(TransferQueries.HasActiveTransfer, new { UserId = request.FromUserId }, t))
                throw new ConflictException("Transfer", "An active transfer already exists for the current owner.");

            var transferId = Guid.NewGuid();
            var expiration = DateTime.UtcNow.AddDays(7);
            await c.ExecuteAsync(TransferQueries.Create, new
            {
                Id = transferId,
                request.FromUserId,
                request.ToUserId,
                ExpirationDate = expiration,
                request.Reason
            }, t);

            t.Commit();

            await _auditService.LogAdministrativeEventAsync(
                AdministrativeEventType.ADMIN_TRANSFER_STARTED,
                userId: performedByUserId,
                targetUserId: request.ToUserId,
                entityType: "AdministratorTransfer",
                entityId: transferId.ToString(),
                description: $"Transfer initiated from user {request.FromUserId} to {request.ToUserId}",
                ipAddress: ipAddress,
                userAgent: userAgent,
                cancellationToken: ct);

            return await GetByIdAsync(transferId, ct);
        }
        catch
        {
            try { t.Rollback(); } catch { }
            throw;
        }
    }

    public async Task<TransferResponse> ConfirmByOwnerAsync(AcceptTransferRequest request, string? ipAddress = null, string? userAgent = null, CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        using var t = c.BeginTransaction();
        try
        {
            var transfer = await c.QuerySingleOrDefaultAsync(TransferQueries.GetById, new { Id = request.TransferId }, t);
            if (transfer is null) throw new NotFoundException("Transfer", request.TransferId);
            if ((long)transfer.FromUserId != request.UserId) throw new ForbiddenException("Only the current owner can confirm this transfer.");
            if ((string)transfer.Status != "PENDING") throw new ConflictException("Transfer", "Transfer is not in PENDING status.");

            var affected = await c.ExecuteAsync(TransferQueries.ConfirmByOwner, new { Id = request.TransferId }, t);
            if (affected == 0) throw new ConflictException("Transfer", "Could not confirm transfer.");

            t.Commit();

            await _auditService.LogAdministrativeEventAsync(
                AdministrativeEventType.ADMIN_TRANSFER_STARTED,
                userId: request.UserId,
                targetUserId: (long)transfer.ToUserId,
                entityType: "AdministratorTransfer",
                entityId: request.TransferId.ToString(),
                description: $"Transfer confirmed by owner",
                ipAddress: ipAddress,
                userAgent: userAgent,
                cancellationToken: ct);

            return await GetByIdAsync(request.TransferId, ct);
        }
        catch
        {
            try { t.Rollback(); } catch { }
            throw;
        }
    }

    public async Task<TransferResponse> ConfirmByTargetAsync(AcceptTransferRequest request, string? ipAddress = null, string? userAgent = null, CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        using var t = c.BeginTransaction();
        try
        {
            var transfer = await c.QuerySingleOrDefaultAsync(TransferQueries.GetById, new { Id = request.TransferId }, t);
            if (transfer is null) throw new NotFoundException("Transfer", request.TransferId);
            if ((long)transfer.ToUserId != request.UserId) throw new ForbiddenException("Only the target user can confirm this transfer.");
            if ((string)transfer.Status != "CONFIRMED_BY_OWNER") throw new ConflictException("Transfer", "Transfer is not in CONFIRMED_BY_OWNER status.");

            var affected = await c.ExecuteAsync(TransferQueries.ConfirmByTarget, new { Id = request.TransferId }, t);
            if (affected == 0) throw new ConflictException("Transfer", "Could not confirm transfer.");

            t.Commit();

            await _auditService.LogAdministrativeEventAsync(
                AdministrativeEventType.ADMIN_TRANSFER_STARTED,
                userId: request.UserId,
                entityType: "AdministratorTransfer",
                entityId: request.TransferId.ToString(),
                description: $"Transfer confirmed by target user",
                ipAddress: ipAddress,
                userAgent: userAgent,
                cancellationToken: ct);

            return await GetByIdAsync(request.TransferId, ct);
        }
        catch
        {
            try { t.Rollback(); } catch { }
            throw;
        }
    }

    public async Task<TransferResponse> CompleteAsync(Guid transferId, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        using var t = c.BeginTransaction();
        try
        {
            var transfer = await c.QuerySingleOrDefaultAsync(TransferQueries.GetById, new { Id = transferId }, t);
            if (transfer is null) throw new NotFoundException("Transfer", transferId);
            if ((string)transfer.Status != "CONFIRMED_BY_TARGET") throw new ConflictException("Transfer", "Transfer is not ready to complete.");
            if ((long)transfer.FromUserId != performedByUserId)
                throw new ForbiddenException("Only the current system owner can complete this transfer.");

            var affected = await c.ExecuteAsync(TransferQueries.Complete, new { Id = transferId }, t);
            if (affected == 0) throw new ConflictException("Transfer", "Could not complete transfer.");

            var fromUserId = (long)transfer.FromUserId;
            var toUserId = (long)transfer.ToUserId;

            await c.ExecuteAsync(UserQueries.DisableMfa, new { Id = fromUserId, UserUpdate = performedByUserId }, t);
            await c.ExecuteAsync(
                @"UPDATE security.user
                  SET issystemowner = false,
                      usertypeid = (SELECT id FROM security.usertype WHERE code = 'ADMIN'),
                      userupdate = @UserUpdate,
                      dateupdate = NOW()
                  WHERE id = @Id", new { Id = fromUserId, UserUpdate = performedByUserId }, t);
            await c.ExecuteAsync(
                @"UPDATE security.user
                  SET issystemowner = true,
                      usertypeid = (SELECT id FROM security.usertype WHERE code = 'SUPERADMIN'),
                      userupdate = @UserUpdate,
                      dateupdate = NOW()
                  WHERE id = @Id", new { Id = toUserId, UserUpdate = performedByUserId }, t);
            await c.ExecuteAsync(SetupQueries.SetSystemOwner, new { SystemOwnerId = toUserId }, t);

            t.Commit();

            await _auditService.LogAdministrativeEventAsync(
                AdministrativeEventType.ADMIN_TRANSFER_COMPLETED,
                userId: performedByUserId,
                targetUserId: toUserId,
                entityType: "AdministratorTransfer",
                entityId: transferId.ToString(),
                description: $"System ownership transferred from user {fromUserId} to {toUserId}",
                ipAddress: ipAddress,
                userAgent: userAgent,
                cancellationToken: ct);

            return await GetByIdAsync(transferId, ct);
        }
        catch
        {
            try { t.Rollback(); } catch { }
            throw;
        }
    }

    public async Task<TransferResponse> CancelAsync(Guid transferId, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        using var t = c.BeginTransaction();
        try
        {
            var transfer = await c.QuerySingleOrDefaultAsync(TransferQueries.GetById, new { Id = transferId }, t);
            if (transfer is null) throw new NotFoundException("Transfer", transferId);
            if (performedByUserId != (long)transfer.FromUserId && performedByUserId != (long)transfer.ToUserId)
                throw new ForbiddenException("Only the users involved in this transfer can cancel it.");

            var affected = await c.ExecuteAsync(TransferQueries.Cancel, new { Id = transferId }, t);
            if (affected == 0) throw new ConflictException("Transfer", "Could not cancel transfer.");

            t.Commit();

            await _auditService.LogAdministrativeEventAsync(
                AdministrativeEventType.ADMIN_TRANSFER_REJECTED,
                userId: performedByUserId,
                entityType: "AdministratorTransfer",
                entityId: transferId.ToString(),
                description: $"Transfer cancelled",
                ipAddress: ipAddress,
                userAgent: userAgent,
                cancellationToken: ct);

            return await GetByIdAsync(transferId, ct);
        }
        catch
        {
            try { t.Rollback(); } catch { }
            throw;
        }
    }

    public async Task<IReadOnlyList<TransferResponse>> GetPendingAsync(long userId, CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        var transfers = await c.QueryAsync(TransferQueries.GetPendingTransfers, new { UserId = userId });
        return transfers.Select(t => (TransferResponse)EntityMapper.MapTransfer(t)).ToList();
    }

    public async Task<TransferResponse> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        var transfer = await c.QuerySingleOrDefaultAsync(TransferQueries.GetById, new { Id = id });
        if (transfer is null) throw new NotFoundException("Transfer", id);
        return EntityMapper.MapTransfer(transfer);
    }
}
