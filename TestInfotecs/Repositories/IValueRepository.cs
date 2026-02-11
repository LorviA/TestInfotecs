using TestInfotecs.Models;

namespace TestInfotecs.Repositories
{
    public interface IValueRepository
    {
        Task DeleteByFileNameAsync(string fileName, CancellationToken cancellationToken = default);
        Task BulkInsertAsync(IEnumerable<Values> values, CancellationToken cancellationToken = default);
        Task<List<Values>> GetLatestByFileNameAsync(string fileName, int count, CancellationToken cancellationToken = default);
    }
}
