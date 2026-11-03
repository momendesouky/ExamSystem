namespace Shared.Dtos
{
    public record AttemptDto
    {
        public int Id { get; set; }
        public int ExamId { get; set; }
        public string ExamTitle { get; set; } = string.Empty;
        public int AttemptNumber { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime? SubmittedAt { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal AutoScore { get; set; }
        public decimal? FinalScore { get; set; }
        public bool? Passed { get; set; }
    }
}
