using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Auth0rize.Domain.ValueObjects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth0rize.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class CompanyController : ControllerBase
{
    private readonly ICompanyService _companyService;
    private readonly ILogger<CompanyController> _logger;

    public CompanyController(ICompanyService companyService, ILogger<CompanyController> logger)
    {
        _companyService = companyService;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Policy = "companies.read")]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<CompanyResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCompanies([FromQuery] long domainId, [FromQuery] PaginationParams pagination, CancellationToken cancellationToken)
    {
        var result = await _companyService.GetByDomainIdAsync(domainId, pagination, cancellationToken);
        return Ok(ApiResponse<PagedResponse<CompanyResponse>>.Ok(result));
    }

    [HttpGet("{id:long}")]
    [Authorize(Policy = "companies.read")]
    [ProducesResponseType(typeof(ApiResponse<CompanyResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCompany(long id, CancellationToken cancellationToken)
    {
        var result = await _companyService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<CompanyResponse>.Ok(result));
    }

    [HttpPost]
    [Authorize(Policy = "companies.create")]
    [ProducesResponseType(typeof(ApiResponse<CompanyResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateCompany([FromBody] CreateCompanyRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _companyService.CreateAsync(request, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<CompanyResponse>.Ok(result));
    }

    [HttpPut("{id:long}")]
    [Authorize(Policy = "companies.update")]
    [ProducesResponseType(typeof(ApiResponse<CompanyResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateCompany(long id, [FromBody] UpdateCompanyRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _companyService.UpdateAsync(id, request, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse<CompanyResponse>.Ok(result));
    }

    [HttpDelete("{id:long}")]
    [Authorize(Policy = "companies.delete")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCompany(long id, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _companyService.DeleteAsync(id, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse.Ok("Company deleted."));
    }

    [HttpGet("{id:long}/users")]
    [Authorize(Policy = "companies.read")]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<object>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCompanyUsers(long id, [FromQuery] PaginationParams pagination, CancellationToken cancellationToken)
    {
        var result = await _companyService.GetUsersAsync(id, pagination, cancellationToken);
        return Ok(ApiResponse<PagedResponse<object>>.Ok(result));
    }

    [HttpPost("{id:long}/users")]
    [Authorize(Policy = "companies.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> AssignUser(long id, [FromBody] AssignCompanyRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var assignRequest = request with { CompanyId = id };
        await _companyService.AssignUserAsync(assignRequest, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse.Ok("User assigned to company."));
    }

    [HttpPut("{id:long}/users/{userId:long}")]
    [Authorize(Policy = "companies.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateUser(long id, long userId, [FromBody] UpdateCompanyUserRequest request, CancellationToken cancellationToken)
    {
        var performedBy = long.Parse(User.FindFirst("sub")!.Value);
        var updateRequest = request with { UserId = userId, CompanyId = id };
        await _companyService.UpdateUserAsync(updateRequest, performedBy, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse.Ok("Company user updated."));
    }

    [HttpDelete("{id:long}/users/{userId:long}")]
    [Authorize(Policy = "companies.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveUser(long id, long userId, CancellationToken cancellationToken)
    {
        var performedBy = long.Parse(User.FindFirst("sub")!.Value);
        await _companyService.RemoveUserAsync(userId, id, performedBy, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse.Ok("User removed from company."));
    }
}
