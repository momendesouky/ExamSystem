using Domain.Entities.QuestionModule;

namespace Domain.Entities.AttemptModule
{
    public class AttemptAnswer : BaseEntity<int>
    {
        public int AttemptId { get; set; }
        public Attempt? Attempt { get; set; }
        public int QuestionId { get; set; }
        public Question? Question { get; set; }
        public int? ChoiceId { get; set; }
        public Choice? Choice { get; set; }
        public string? EssayText { get; set; }
        public bool? IsCorrect { get; set; }
        public decimal? EssayScore { get; set; }
    }
}
