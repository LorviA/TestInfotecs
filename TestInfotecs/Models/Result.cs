using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TestInfotecs.Models
{
    public class Result
    {
        public Guid Id { get; set; }

        [MaxLength(255)]
        public string? FileName { get; set; }

        public DateTime FirstExecutionTime { get; set; }

        public double TimeDeltaSeconds { get; set; }

        public double AvgExecutionTime { get; set; }

        public double AvgValue { get; set; }

        public double MedianValue { get; set; }

        public double MaxValue { get; set; }

        public double MinValue { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
