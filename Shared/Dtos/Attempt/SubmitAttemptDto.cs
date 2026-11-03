namespace Shared.Dtos
{
    public record SubmitAttemptDto
    {
        public List<AnswerInputDto> Answers { get; set; } = new();
    }
}
