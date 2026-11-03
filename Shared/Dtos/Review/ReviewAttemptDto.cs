namespace Shared.Dtos
{
    public record ReviewAttemptDto
    {
        public int AttemptId { get; set; }
        public int ExamId { get; set; }
        public string ExamTitle { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public int AttemptNumber { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal AutoScore { get; set; }
        public decimal? FinalScore { get; set; }
        public bool? Passed { get; set; }
        public List<ReviewAnswerDto>? Answers { get; set; }
    }
}
