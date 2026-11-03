using Domain.Entities;
using System.Linq.Expressions;
namespace Domain.Contracts
{
    public interface ISpecifications<TEntity, T> where TEntity : BaseEntity<T>
    {
        public Expression<Func<TEntity, bool>>? Criteria { get; }
        public List<Expression<Func<TEntity, object>>> IncludeExpressions { get; }
        
        public List<string> IncludeStrings { get; }
    }
}
