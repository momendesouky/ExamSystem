namespace Shared.Dtos
{
    public record CreateQuestionDto
    {
        public string Text { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public decimal Points { get; set; }
        public int SubjectId { get; set; }
        public List<ChoiceInputDto> Choices { get; set; } = new();
    }
}
