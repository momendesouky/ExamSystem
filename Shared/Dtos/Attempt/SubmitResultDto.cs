namespace Shared.Dtos
{
    public record SubmitResultDto
    {
        public int AttemptId { get; set; }
        public int AttemptNumber { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal AutoScore { get; set; }
        public decimal TotalObjectivePoints { get; set; }
        public DateTime SubmittedAt { get; set; }
        public string Message { get; set; } = string.Empty;
        
        public decimal? FinalScore { get; set; }
        public bool? Passed { get; set; }
    }
}
