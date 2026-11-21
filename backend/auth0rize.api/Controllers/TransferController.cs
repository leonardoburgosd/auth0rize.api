using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth0rize.Api.Controllers;

[ApiController]
[Route("api/v1/Transfer")]
[Authorize]
public sealed class TransferController : ControllerBase
{
    private readonly ITransferService _transferService;
    private readonly ILogger<TransferController> _logger;

    public TransferController(ITransferService transferService, ILogger<TransferController> logger)
    {
        _transferService = transferService;
        _logger = logger;
    }

    [HttpPost]
    [Authorize(Policy = "transfers.create")]
    [ProducesResponseType(typeof(ApiResponse<TransferResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateTransfer([FromBody] CreateTransferRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _transferService.CreateAsync(request, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<TransferResponse>.Ok(result));
    }

    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TransferResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTransfers(CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _transferService.GetPendingAsync(userId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<TransferResponse>>.Ok(result));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "transfers.read")]
    [ProducesResponseType(typeof(ApiResponse<TransferResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTransfer(Guid id, CancellationToken cancellationToken)
    {
        var result = await _transferService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<TransferResponse>.Ok(result));
    }

    [HttpPost("{id:guid}/accept")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<TransferResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AcceptTransfer(Guid id, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var request = new AcceptTransferRequest { TransferId = id, UserId = userId };
        var result = await _transferService.ConfirmByTargetAsync(request, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse<TransferResponse>.Ok(result));
    }

    [HttpPost("{id:guid}/confirm-owner")]
    [Authorize(Policy = "transfers.accept")]
    [ProducesResponseType(typeof(ApiResponse<TransferResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConfirmOwnerTransfer(Guid id, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var request = new AcceptTransferRequest { TransferId = id, UserId = userId };
        var result = await _transferService.ConfirmByOwnerAsync(request, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse<TransferResponse>.Ok(result));
    }

    [HttpPost("{id:guid}/complete")]
    [Authorize(Policy = "transfers.accept")]
    [ProducesResponseType(typeof(ApiResponse<TransferResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CompleteTransfer(Guid id, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _transferService.CompleteAsync(id, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse<TransferResponse>.Ok(result));
    }

    [HttpPost("{id:guid}/reject")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<TransferResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RejectTransfer(Guid id, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var request = new AcceptTransferRequest { TransferId = id, UserId = userId };
        var result = await _transferService.CancelAsync(id, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse<TransferResponse>.Ok(result));
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<TransferResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CancelTransfer(Guid id, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _transferService.CancelAsync(id, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse<TransferResponse>.Ok(result));
    }
}
