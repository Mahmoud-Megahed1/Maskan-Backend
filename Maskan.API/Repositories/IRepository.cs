using System.Linq.Expressions;
namespace Maskan.API.Repositories
{
    public interface IRepository<T> where T : class
    {
        Task<T?> GetByIdAsync(int id); 
        Task<IReadOnlyList<T>> GetAllAsync();
        Task<T?> FindFirstAsync(Expression<Func<T, bool>> predicate);
        Task<bool> AnyAsync (Expression<Func<T,bool>> predicate);
        Task AddAsync (T entity);
        void Update(T entity);
        void Delete(T entity);


    }
}
