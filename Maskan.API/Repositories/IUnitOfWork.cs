namespace Maskan.API.Repositories
{
    public interface IUnitOfWork
    {
        IPropertyRepository Properties { get; }
        IRepository<TEntity> Repository<TEntity>() where TEntity : class;
        Task<int> CompleteAsync();
    }
}
