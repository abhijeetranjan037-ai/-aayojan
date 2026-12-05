using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Auth;

namespace EventManagement.Application.Interfaces;

public interface IUserManagementService
{
    Task<PagedResult<UserProfileDto>> GetUsersAsync(string? search = null, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<UserProfileDto> UpdateUserRoleAsync(string targetUserId, string newRole, string actingAdminId, CancellationToken cancellationToken = default);
    Task<UserProfileDto> UpdateUserStatusAsync(string targetUserId, bool isActive, string actingAdminId, CancellationToken cancellationToken = default);
}
