namespace Shared.Dtos
{
    public record CreateExamDto
    {
        public string Title { get; set; } = string.Empty;
        public int SubjectId { get; set; }
        public int DurationMinutes { get; set; }
        public decimal? PassingScore { get; set; }
        public List<int> QuestionIds { get; set; } = new();
        
        public List<CreateEssayDto> Essays { get; set; } = new();
    }
}
