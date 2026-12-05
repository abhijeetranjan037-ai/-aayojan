using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace EventManagement.Infrastructure.Services;

public sealed class UserLookupService(UserManager<ApplicationUser> userManager) : IUserLookupService
{
    public async Task<BasicUserInfo?> GetByIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId);
        return user is null
            ? null
            : new BasicUserInfo(user.Id, user.Email ?? string.Empty, user.FullName, user.IsActive);
    }
}
