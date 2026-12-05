using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Reports;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
public sealed class ReportsController(
    IReportService reportService,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet("admin/dashboard")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(ApiResponse<AdminDashboardDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAdminDashboard(CancellationToken cancellationToken = default)
    {
        var dashboard = await reportService.GetAdminDashboardAsync(cancellationToken);
        return Ok(ApiResponse<AdminDashboardDto>.Ok(dashboard));
    }

    [HttpGet("organiser/dashboard")]
    [ProducesResponseType(typeof(ApiResponse<OrganiserDashboardDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOrganiserDashboard(CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException("User is not authenticated.");
        var dashboard = await reportService.GetOrganiserDashboardAsync(
            userId,
            currentUser.IsInRole(AppRoles.Admin),
            cancellationToken);

        return Ok(ApiResponse<OrganiserDashboardDto>.Ok(dashboard));
    }

    [HttpGet("attendance")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<EventAttendanceReportDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAttendanceReport(
        [FromQuery] int? eventId = null,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException("User is not authenticated.");
        var report = await reportService.GetAttendanceReportAsync(
            userId,
            currentUser.IsInRole(AppRoles.Admin),
            eventId,
            cancellationToken);

        return Ok(ApiResponse<IReadOnlyList<EventAttendanceReportDto>>.Ok(report));
    }
}
