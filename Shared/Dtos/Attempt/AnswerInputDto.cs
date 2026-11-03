namespace Shared.Dtos
{
    public record AnswerInputDto
    {
        public int QuestionId { get; set; }
        public int? ChoiceId { get; set; }
        public string? EssayText { get; set; }
    }
}
