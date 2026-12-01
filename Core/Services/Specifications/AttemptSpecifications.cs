using Domain.Entities.AttemptModule;
using Services.Specifications;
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
    internal class StudentAttemptsOfExamSpecification : BaseSpecifications<Attempt, int>
    {
        public StudentAttemptsOfExamSpecification(string studentId, int examId)
            : base(a => a.StudentId == studentId && a.ExamId == examId)
        {
        }
    }
    
    internal class AttemptFullSpecification : BaseSpecifications<Attempt, int>
    {
        public AttemptFullSpecification(int attemptId) : base(a => a.Id == attemptId)
        {
            AddIncludes("Exam");
            AddIncludes("Exam.ExamQuestions.Question");
            AddIncludes("Answers");
            AddIncludes("Answers.Question.Choices");
            AddIncludes("Answers.Choice");
        }
    }

    internal class AttemptsToReviewSpecification : BaseSpecifications<Attempt, int>
    {
        public AttemptsToReviewSpecification(int examId)
            : base(a => a.ExamId == examId && a.Status == AttemptStatus.Submitted)
        {
            AddIncludes("Exam");
        }
    }

