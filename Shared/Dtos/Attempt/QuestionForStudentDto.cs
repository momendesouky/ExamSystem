namespace Shared.Dtos
{
    public record QuestionForStudentDto
    {
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public decimal Points { get; set; }
        public List<ChoiceForStudentDto> Choices { get; set; } = new();
    }
}
