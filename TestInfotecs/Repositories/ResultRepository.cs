using Microsoft.EntityFrameworkCore;
using TestInfotecs.Dtos;
using TestInfotecs.Models;
using TestInfotecs.Data;

namespace TestInfotecs.Repositories
{
    public class ResultRepository(ApplicationDbContext context) : IResultRepository
    {
        public async Task UpsertAsync(Result result, CancellationToken cancellationToken = default)
        {
            var existing = await context.Results
                .FirstOrDefaultAsync(r => r.FileName == result.FileName, cancellationToken);

            if (existing != null)
            {
                context.Entry(existing).CurrentValues.SetValues(result);
            }
            else
            {
                await context.Results.AddAsync(result, cancellationToken);
            }

            await context.SaveChangesAsync(cancellationToken);
        }

        public async Task<List<Result>> GetFilteredAsync(ResultFilterDto filter, CancellationToken cancellationToken = default)
        {
            var query = context.Results.AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.FileName))
            {
                query = query.Where(r => r.FileName.Contains(filter.FileName));
            }

            if (filter.StartDateFrom.HasValue)
            {
                query = query.Where(r => r.FirstExecutionTime >= filter.StartDateFrom.Value);
            }

            if (filter.StartDateTo.HasValue)
            {
                query = query.Where(r => r.FirstExecutionTime <= filter.StartDateTo.Value);
            }

            if (filter.AvgValueFrom.HasValue)
            {
                query = query.Where(r => r.AvgValue >= filter.AvgValueFrom.Value);
            }

            if (filter.AvgValueTo.HasValue)
            {
                query = query.Where(r => r.AvgValue <= filter.AvgValueTo.Value);
            }

            if (filter.AvgExecutionTimeFrom.HasValue)
            {
                query = query.Where(r => r.AvgExecutionTime >= filter.AvgExecutionTimeFrom.Value);
            }

            if (filter.AvgExecutionTimeTo.HasValue)
            {
                query = query.Where(r => r.AvgExecutionTime <= filter.AvgExecutionTimeTo.Value);
            }

            return await query
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync(cancellationToken);
        }
    }
}
