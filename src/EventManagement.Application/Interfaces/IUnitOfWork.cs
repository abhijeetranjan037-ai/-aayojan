using EventManagement.Domain.Entities;

namespace EventManagement.Application.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IEventRepository Events { get; }
    IBookingRepository Bookings { get; }
    IRepository<EventCategory> Categories { get; }
    IRepository<Notification> Notifications { get; }
    IRepository<RefreshToken> RefreshTokens { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default);
    Task<TResult> ExecuteInTransactionAsync<TResult>(Func<CancellationToken, Task<TResult>> action, CancellationToken cancellationToken = default);
}
