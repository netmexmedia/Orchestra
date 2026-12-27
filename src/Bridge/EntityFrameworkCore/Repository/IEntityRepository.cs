using System.Linq.Expressions;

namespace Orchestra.Bridge.EntityFrameworkCore.Repository;

public interface IEntityRepository<TEntity> where TEntity : class
{
    Task<TEntity?> FindAsync(object id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TEntity>> FindAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TEntity>> FindByAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default);
    Task<TEntity?> FindOneByAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default);
    Task<int> CountAsync(Expression<Func<TEntity, bool>>? predicate = null, CancellationToken cancellationToken = default);
    IQueryable<TEntity> CreateQueryBuilder();
    void Add(TEntity entity);
    void Remove(TEntity entity);
}