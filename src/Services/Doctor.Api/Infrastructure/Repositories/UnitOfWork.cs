namespace Doctor.Api.Infrastructure.Repositories
{
    /// <summary>
    /// EF Core implementation of the commit boundary around the Doctor database. NOTE: it only saves; domain
    /// events raised by aggregates are not dispatched here yet.
    /// </summary>
    public class UnitOfWork: IUnitOfWork
    {

        private readonly DoctorDbContext _ddb;

        public UnitOfWork(DoctorDbContext ddb)
        {
            _ddb = ddb;
        }

        public Task<int> SaveChangesAsync(CancellationToken ct = default)
        {
            return _ddb.SaveChangesAsync(ct);
        }

        public async Task<IDisposable> BeginTransactionAsync(CancellationToken ct = default)
        {
            return await _ddb.Database.BeginTransactionAsync(ct);
        }
    }
}
