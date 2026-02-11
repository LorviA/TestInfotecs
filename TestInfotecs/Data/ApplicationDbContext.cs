using Microsoft.EntityFrameworkCore;
using System.Security.Principal;
using TestInfotecs.Models;

namespace TestInfotecs.Data
{
    public class ApplicationDbContext: DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options): base (options) { }
        public DbSet<Values> Values { get; set; }
        public DbSet<Result> Results { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {

            modelBuilder.Entity<Values>().ToTable("Values");
            modelBuilder.Entity<Result>().ToTable("Results");

            modelBuilder.Entity<Values>(entity =>
            {
                entity.HasIndex(v => new { v.FileName, v.Date });
            });

            modelBuilder.Entity<Result>(entity =>
            {
                entity.HasIndex(r => r.FileName).IsUnique();
                entity.HasIndex(r => r.FirstExecutionTime);
                entity.HasIndex(r => r.AvgValue);
                entity.HasIndex(r => r.AvgExecutionTime);
            });
        }
    }
}
