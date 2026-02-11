namespace TestInfotecs.Dtos
{
    public class UploadResponseDto
    {
        public string FileName { get; set; } = string.Empty;
        public int ProcessedRecords { get; set; }
        public double TimeDeltaSeconds { get; set; }

        public double AvgExecutionTime { get; set; }
        public double AvgValue { get; set; }
        public double MedianValue { get; set; }
        public double MaxValue { get; set; }
        public double MinValue { get; set; }
    }
}
