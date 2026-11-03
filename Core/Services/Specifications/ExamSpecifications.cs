using Domain.Entities.ExamModule;
using System.Linq.Expressions;

namespace Services.Specifications
{
    
    internal class ExamFullSpecification : BaseSpecifications<Exam, int>
    {
        public ExamFullSpecification(int examId) : base(e => e.Id == examId)
        {
            AddIncludes(e => e.Subject);
            AddIncludes(e => e.ExamQuestions);
            AddIncludes("ExamQuestions.Question.Choices");
        }
    }
}

namespace Services.Specifications
{
    
    internal class AvailableExamsSpecification : BaseSpecifications<Exam, int>
    {
        public AvailableExamsSpecification() : base(e => e.IsPublished && !e.IsGenerated)
        {
            AddIncludes(e => e.Subject);
            AddIncludes(e => e.ExamQuestions);
        }
    }
}

namespace Services.Specifications
{
    
    internal class InstructorExamsSpecification : BaseSpecifications<Exam, int>
    {
        public InstructorExamsSpecification(string instructorId) : base(e => e.InstructorId == instructorId)
        {
            AddIncludes(e => e.Subject);
            AddIncludes(e => e.ExamQuestions);
        }
    }
}
