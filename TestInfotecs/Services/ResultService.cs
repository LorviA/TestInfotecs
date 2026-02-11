using TestInfotecs.Dtos;
using TestInfotecs.Models;
using TestInfotecs.Repositories;

namespace TestInfotecs.Services
{
    public class ResultService(IResultRepository resultRepository) : IResultService
    {
        public async Task<List<Result>> GetFilteredResultsAsync(ResultFilterDto filter, CancellationToken cancellationToken = default)
        {
            return await resultRepository.GetFilteredAsync(filter, cancellationToken);
        }
    }
}
