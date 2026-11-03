using Domain.Entities.QuestionModule;
using System.Linq.Expressions;

namespace Services.Specifications
{
    internal class QuestionWithChoicesSpecification : BaseSpecifications<Question, int>
    {
        public QuestionWithChoicesSpecification(Expression<Func<Question, bool>>? criteria = null) : base(criteria)
        {
            AddIncludes(q => q.Choices);
            AddIncludes(q => q.Subject);
        }
    }
}
