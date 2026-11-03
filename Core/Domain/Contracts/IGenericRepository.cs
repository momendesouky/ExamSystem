using Domain.Entities;
namespace Domain.Contracts
{
    public interface IGenericRepository<TEntity, T> where TEntity : BaseEntity<T>
    {
        
        Task<IEnumerable<TEntity>> GetAllAsync(bool AsNoTracking = false);
        
        Task<TEntity?> GetByIdAsync(T id);
        
        Task AddAsync(TEntity entity);
        
        void Delete(TEntity entity);
        
        void Update(TEntity entity);
        #region specifications
        Task<IEnumerable<TEntity>> GetAllAsync(ISpecifications<TEntity, T> specifications);
        Task<TEntity?> GetByIdAsync(ISpecifications<TEntity, T> specifications);
        #endregion
    }
}
