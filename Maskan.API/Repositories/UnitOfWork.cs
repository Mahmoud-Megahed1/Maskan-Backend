using Maskan.API.Data; 
namespace Maskan.API.Repositories
{
    public class UnitOfWork : IUnitOfWork {
        private readonly ApplicationDbContext _context;
        private readonly Dictionary<Type, object> _repositories = new();
        private IPropertyRepository? _properties; 

        public UnitOfWork (ApplicationDbContext context) => _context = context;
        public IPropertyRepository Properties => _properties ??= new PropertyRepository(_context);
        public IRepository<TEntity> Repository<TEntity> () where TEntity : class
        {
            var type = typeof(TEntity); 
            if (!_repositories.TryGetValue(type , out var repo))
            {
                repo = new Repository<TEntity>(_context);
                _repositories[type] = repo;
            }
            return (IRepository<TEntity>)repo;
        }
        public async Task<int> CompleteAsync() => await _context.SaveChangesAsync();

    }
    
}
