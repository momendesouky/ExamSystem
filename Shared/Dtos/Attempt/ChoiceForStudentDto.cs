namespace Shared.Dtos
{
    public record ChoiceForStudentDto
    {
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty;
    }
}
