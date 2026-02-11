using Microsoft.EntityFrameworkCore;
using System;
using TestInfotecs.Data;
using TestInfotecs.Models;

namespace TestInfotecs.Repositories
{
    public class ValueRepository(ApplicationDbContext context) : IValueRepository
    {
        public async Task DeleteByFileNameAsync(string fileName, CancellationToken cancellationToken = default)
        {
            await context.Values
                .Where(v => v.FileName == fileName)
                .ExecuteDeleteAsync(cancellationToken);
        }

        public async Task BulkInsertAsync(IEnumerable<Values> values, CancellationToken cancellationToken = default)
        {
            await context.Values.AddRangeAsync(values, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }

        public async Task<List<Values>> GetLatestByFileNameAsync(string fileName, int count, CancellationToken cancellationToken = default)
        {
            return await context.Values
                .Where(v => v.FileName == fileName)
                .OrderByDescending(v => v.Date)
                .Take(count)
                .ToListAsync(cancellationToken);
        }
    }
}
