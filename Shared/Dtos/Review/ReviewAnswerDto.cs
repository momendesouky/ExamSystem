namespace Shared.Dtos
{
    public record ReviewAnswerDto
    {
        public int AnswerId { get; set; }
        public int QuestionId { get; set; }
        public string QuestionText { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public decimal Points { get; set; }
        public List<ChoiceDto> Choices { get; set; } = new();
        public string? StudentChoiceText { get; set; }
        public bool? IsCorrect { get; set; }
        public string? EssayText { get; set; }
        public decimal? EssayScore { get; set; }
    }
}
