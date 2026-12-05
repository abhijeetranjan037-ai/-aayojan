using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Auth;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Constants;
using EventManagement.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Services;

public sealed class UserManagementService(UserManager<ApplicationUser> userManager) : IUserManagementService
{
    public async Task<PagedResult<UserProfileDto>> GetUsersAsync(
        string? search = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var q = userManager.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            q = q.Where(u =>
                u.FullName.Contains(term) ||
                (u.Email != null && u.Email.Contains(term)) ||
                (u.Department != null && u.Department.Contains(term)));
        }

        var normalizedPage = Math.Max(1, page);
        var normalizedSize = Math.Clamp(pageSize, 1, 100);
        var totalCount = await q.CountAsync(cancellationToken);

        var users = await q
            .OrderByDescending(u => u.CreatedAtUtc)
            .Skip((normalizedPage - 1) * normalizedSize)
            .Take(normalizedSize)
            .ToListAsync(cancellationToken);

        var items = new List<UserProfileDto>(users.Count);
        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);
            items.Add(new UserProfileDto(
                user.Id,
                user.FullName,
                user.Email ?? string.Empty,
                user.PhoneNumber,
                user.Department,
                user.JobTitle,
                roles.ToList(),
                user.IsActive,
                user.CreatedAtUtc));
        }

        return new PagedResult<UserProfileDto>
        {
            Items = items,
            Page = normalizedPage,
            PageSize = normalizedSize,
            TotalCount = totalCount
        };
    }

    public async Task<UserProfileDto> UpdateUserRoleAsync(
        string targetUserId,
        string newRole,
        string actingAdminId,
        CancellationToken cancellationToken = default)
    {
        if (!AppRoles.All.Contains(newRole))
        {
            throw new BadRequestException($"Invalid role '{newRole}'.");
        }

        if (targetUserId == actingAdminId && newRole != AppRoles.Admin)
        {
            throw new BadRequestException("Administrators cannot remove their own Admin role.");
        }

        var user = await userManager.FindByIdAsync(targetUserId)
            ?? throw new NotFoundException("User not found.");

        var currentRoles = await userManager.GetRolesAsync(user);
        if (currentRoles.Count > 0)
        {
            await userManager.RemoveFromRolesAsync(user, currentRoles);
        }

        await userManager.AddToRoleAsync(user, newRole);
        user.UpdatedAtUtc = DateTime.UtcNow;
        await userManager.UpdateAsync(user);

        var updatedRoles = await userManager.GetRolesAsync(user);
        return new UserProfileDto(
            user.Id,
            user.FullName,
            user.Email ?? string.Empty,
            user.PhoneNumber,
            user.Department,
            user.JobTitle,
            updatedRoles.ToList(),
            user.IsActive,
            user.CreatedAtUtc);
    }

    public async Task<UserProfileDto> UpdateUserStatusAsync(
        string targetUserId,
        bool isActive,
        string actingAdminId,
        CancellationToken cancellationToken = default)
    {
        if (targetUserId == actingAdminId && !isActive)
        {
            throw new BadRequestException("Administrators cannot deactivate their own account.");
        }

        var user = await userManager.FindByIdAsync(targetUserId)
            ?? throw new NotFoundException("User not found.");

        user.IsActive = isActive;
        user.UpdatedAtUtc = DateTime.UtcNow;
        await userManager.UpdateAsync(user);

        var roles = await userManager.GetRolesAsync(user);
        return new UserProfileDto(
            user.Id,
            user.FullName,
            user.Email ?? string.Empty,
            user.PhoneNumber,
            user.Department,
            user.JobTitle,
            roles.ToList(),
            user.IsActive,
            user.CreatedAtUtc);
    }
}
