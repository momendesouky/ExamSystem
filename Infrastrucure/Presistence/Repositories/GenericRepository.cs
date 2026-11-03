using Domain.Contracts;
using Domain.Entities;
using Presistence.Data;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Presistence.Repositories
{
    internal class GenericRepository<TEntity, T>(ExamDbContext _context)
        : IGenericRepository<TEntity, T> where TEntity : BaseEntity<T>
    {
        public async Task AddAsync(TEntity entity)
           => await _context.Set<TEntity>().AddAsync(entity);
        public void Delete(TEntity entity)
        => _context.Set<TEntity>().Remove(entity);

        public async Task<IEnumerable<TEntity>> GetAllAsync(bool AsNoTracking = false)
        => AsNoTracking ? await _context.Set<TEntity>().AsNoTracking().ToListAsync()
            : await _context.Set<TEntity>().ToListAsync();

        public async Task<IEnumerable<TEntity>> GetAllAsync(ISpecifications<TEntity, T> specifications)
           => await SpecificationEvulator.CreateQuery(_context.Set<TEntity>().AsQueryable(), specifications).ToListAsync();

        public async Task<TEntity?> GetByIdAsync(T id)
        => await _context.Set<TEntity>().FindAsync(id);

        public async Task<TEntity?> GetByIdAsync(ISpecifications<TEntity, T> specifications)
            => await SpecificationEvulator.CreateQuery(_context.Set<TEntity>().AsQueryable(), specifications).FirstOrDefaultAsync();

        public void Update(TEntity entity)
        => _context.Set<TEntity>().Update(entity);
    }
}
