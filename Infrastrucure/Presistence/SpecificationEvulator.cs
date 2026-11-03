using Domain.Contracts;
using Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Presistence
{
    public class SpecificationEvulator
    {
        public static IQueryable<TEntity> CreateQuery<TEntity, T>(IQueryable<TEntity> inputquery,
            ISpecifications<TEntity, T> specifications) where TEntity : BaseEntity<T>
        {
            var query = inputquery;
            if (specifications.Criteria is not null)
            {
                query = query.Where(specifications.Criteria);
            }
            if (specifications.IncludeExpressions.Count > 0)
            {
                foreach (var exp in specifications.IncludeExpressions)
                {
                    query = query.Include(exp);
                }
            }
            if (specifications.IncludeStrings.Count > 0)
            {
                foreach (var path in specifications.IncludeStrings)
                {
                    query = query.Include(path);
                }
            }
            return query;
        }

    }
}
