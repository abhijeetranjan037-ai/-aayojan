namespace EventManagement.Application.Interfaces;

public sealed record BasicUserInfo(string Id, string Email, string FullName, bool IsActive);

public interface IUserLookupService
{
    Task<BasicUserInfo?> GetByIdAsync(string userId, CancellationToken cancellationToken = default);
}
