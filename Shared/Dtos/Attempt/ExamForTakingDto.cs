namespace Shared.Dtos
{
    public record ExamForTakingDto
    {
        public int AttemptId { get; set; }
        public int AttemptNumber { get; set; }
        public int ExamId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public int RemainingMinutes { get; set; }
        public List<QuestionForStudentDto> Questions { get; set; } = new();
        public List<AnswerInputDto> Answers { get; set; } = new();
    }
}
