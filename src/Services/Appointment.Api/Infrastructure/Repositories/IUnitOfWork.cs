namespace Appointment.Api.Infrastructure.Repositories
{
    /// <summary>
    /// Commit boundary for a use case: handlers make all their changes and then call SaveChanges once, so
    /// everything is stored together or not at all.
    /// </summary>
    public interface IUnitOfWork
    {
        Task<int> SaveChangesAsync(CancellationToken ct = default);
        Task<IDisposable> BeginTransactionAsync(CancellationToken ct = default);
    }
}
