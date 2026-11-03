namespace Services.Abstractions.Contracts
{
    public interface IServiceManager
    {
        public IAuthService AuthService { get; }
        public ISubjectService SubjectService { get; }
        public IQuestionService QuestionService { get; }
        public IExamService ExamService { get; }
        public IAttemptService AttemptService { get; }
        public IReviewService ReviewService { get; }
    }
}
