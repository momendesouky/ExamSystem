namespace Shared.Dtos
{
    public record ChoiceInputDto
    {
        public string Text { get; set; } = string.Empty;
        public bool IsCorrect { get; set; }
    }
}
