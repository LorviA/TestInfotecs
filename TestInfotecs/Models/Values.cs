using System.ComponentModel.DataAnnotations;

namespace TestInfotecs.Models
{
    public class Values
    {
        public Guid Id { get; set; }

        [MaxLength(255)]
        [Required]
        public required string? FileName { get; set; }

        public DateTime Date { get; set; }

        public double ExecutionTime { get; set; }

        public double Value { get; set; }
    }
}
