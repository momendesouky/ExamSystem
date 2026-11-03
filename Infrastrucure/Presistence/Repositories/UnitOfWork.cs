using Domain.Contracts;
using Domain.Entities;
using Presistence.Data;
using System.Collections.Generic;

namespace Presistence.Repositories
{
    public class UnitOfWork(ExamDbContext _context) : IUnitOfWork
    {
        private readonly Dictionary<string, object> _repositories = new();
        public IGenericRepository<TEntity, T> GetRepository<TEntity, T>() where TEntity : BaseEntity<T>
        {
            var key = typeof(TEntity).Name;
            if (!_repositories.ContainsKey(key))
            {
                _repositories[key] = new GenericRepository<TEntity, T>(_context);
            }
            return (IGenericRepository<TEntity, T>)_repositories[key];
        }
        public async Task<int> SaveChangesAsync()
            => await _context.SaveChangesAsync();
    }
}
