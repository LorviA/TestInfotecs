using TestInfotecs.Dtos;
using TestInfotecs.Models;

namespace TestInfotecs.Services
{
    public interface IResultService
    {
        Task<List<Result>> GetFilteredResultsAsync(ResultFilterDto filter, CancellationToken cancellationToken = default);
    }
}
