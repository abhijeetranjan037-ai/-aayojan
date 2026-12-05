using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Auth;
using EventManagement.Application.DTOs.Reports;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = AppRoles.Admin)]
public sealed class UsersController(
    IUserManagementService userManagementService,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<UserProfileDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers(
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var users = await userManagementService.GetUsersAsync(search, page, pageSize, cancellationToken);
        return Ok(ApiResponse<PagedResult<UserProfileDto>>.Ok(users));
    }

    [HttpPut("{id}/role")]
    [ProducesResponseType(typeof(ApiResponse<UserProfileDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateRole(
        string id,
        [FromBody] UpdateUserRoleRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var adminId = currentUser.UserId ?? throw new UnauthorizedException("User is not authenticated.");
        var updated = await userManagementService.UpdateUserRoleAsync(id, request.Role, adminId, cancellationToken);
        return Ok(ApiResponse<UserProfileDto>.Ok(updated, $"User role updated to {request.Role}."));
    }

    [HttpPatch("{id}/status")]
    [ProducesResponseType(typeof(ApiResponse<UserProfileDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateStatus(
        string id,
        [FromBody] UpdateUserStatusRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var adminId = currentUser.UserId ?? throw new UnauthorizedException("User is not authenticated.");
        var updated = await userManagementService.UpdateUserStatusAsync(id, request.IsActive, adminId, cancellationToken);
        return Ok(ApiResponse<UserProfileDto>.Ok(updated, "User status updated."));
    }
}
