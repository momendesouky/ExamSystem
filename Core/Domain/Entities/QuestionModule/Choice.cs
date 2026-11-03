namespace Domain.Entities.QuestionModule
{
    public class Choice : BaseEntity<int>
    {
        public string? Text { get; set; }
        public bool IsCorrect { get; set; }
        public int QuestionId { get; set; }
        public Question? Question { get; set; }
    }
}
