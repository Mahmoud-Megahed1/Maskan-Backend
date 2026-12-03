using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Maskan.API.Data;
namespace Maskan.API.Repositories
{
    public class Repository<T> : IRepository<T> where T : class 
    {
        protected readonly ApplicationDbContext _context;
        protected readonly DbSet<T> _dbSet;
        public Repository (ApplicationDbContext context)
        {
            _context = context;
            _dbSet = _context.Set<T>();
        }
        public async Task<T?> GetByIdAsync(int id)
        {
            return await _dbSet.FindAsync(id);
        }
        public async Task<IReadOnlyList<T>> GetAllAsync()
        {
            return await _dbSet.AsNoTracking().ToListAsync();
        }
        public async Task<T?> FindFirstAsync(Expression<Func<T, bool>> predicate)
        {
            return await _dbSet.AsNoTracking().FirstOrDefaultAsync(predicate);
        }
        public async Task<bool> AnyAsync (Expression<Func<T, bool>> predicate)
        {
            return await _dbSet.AnyAsync(predicate);
        }
        public async Task AddAsync (T entity)
        {
            await _dbSet.AddAsync(entity);
        }
        public void Update (T entity)
        {
            _dbSet.Update(entity);
        }
        public void Delete (T entity)
        {
            _dbSet.Remove(entity);
        }
        
    }
}
