using TestInfotecs.Dtos;
using TestInfotecs.Models;

namespace TestInfotecs.Repositories
{
    public interface IResultRepository
    {
        Task UpsertAsync(Result result, CancellationToken cancellationToken = default);
        Task<List<Result>> GetFilteredAsync(ResultFilterDto filter, CancellationToken cancellationToken = default);
    }
}
