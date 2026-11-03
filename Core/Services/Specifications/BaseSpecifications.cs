using Domain.Contracts;
using Domain.Entities;
using System.Linq.Expressions;
namespace Services.Specifications
{
    public abstract class BaseSpecifications<TEntity, T> : ISpecifications<TEntity, T>
        where TEntity : BaseEntity<T>
    {
        protected BaseSpecifications(Expression<Func<TEntity, bool>>? criteria)
        {
            Criteria = criteria;
        }
        public Expression<Func<TEntity, bool>>? Criteria { get; private set; }

        public List<Expression<Func<TEntity, object>>> IncludeExpressions { get; } = new();
        protected void AddIncludes(Expression<Func<TEntity, object>> IncludeExpression)
        {
            IncludeExpressions.Add(IncludeExpression);
        }

        public List<string> IncludeStrings { get; } = new();
        protected void AddIncludes(string IncludePath)
        {
            IncludeStrings.Add(IncludePath);
        }
    }
}
