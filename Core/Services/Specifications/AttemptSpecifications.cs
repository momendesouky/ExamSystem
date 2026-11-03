using Domain.Entities.AttemptModule;

namespace Services.Specifications
{
    
    internal class AttemptsOfStudentSpecification : BaseSpecifications<Attempt, int>
    {
        public AttemptsOfStudentSpecification(string studentId)
            : base(a => a.StudentId == studentId)
        {
            AddIncludes("Exam");
        }
    }
}

namespace Services.Specifications
{
    
    internal class StudentAttemptsOfExamSpecification : BaseSpecifications<Attempt, int>
    {
        public StudentAttemptsOfExamSpecification(string studentId, int examId)
            : base(a => a.StudentId == studentId && a.ExamId == examId)
        {
        }
    }
}

namespace Services.Specifications
{
    
    internal class AttemptFullSpecification : BaseSpecifications<Attempt, int>
    {
        public AttemptFullSpecification(int attemptId) : base(a => a.Id == attemptId)
        {
            AddIncludes("Exam");
            AddIncludes("Answers");
            AddIncludes("Answers.Question.Choices");
            AddIncludes("Answers.Choice");
        }
    }
}

namespace Services.Specifications
{
    
    internal class AttemptsToReviewSpecification : BaseSpecifications<Attempt, int>
    {
        public AttemptsToReviewSpecification(int examId)
            : base(a => a.ExamId == examId && a.Status == AttemptStatus.Submitted)
        {
            AddIncludes("Exam");
        }
    }
}
