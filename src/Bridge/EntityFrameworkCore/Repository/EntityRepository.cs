using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace Orchestra.Bridge.EntityFrameworkCore.Repository;

public class EntityRepository<TEntity>(OrchestraEntityManager em) : IEntityRepository<TEntity>
    where TEntity : class
{
    protected OrchestraEntityManager EntityManager => em;
    protected DbSet<TEntity> Set => em.Set<TEntity>();

    public async Task<TEntity?> FindAsync(object id, CancellationToken cancellationToken = default)
        => await Set.FindAsync([id], cancellationToken);

    public async Task<IReadOnlyList<TEntity>> FindAllAsync(CancellationToken cancellationToken = default)
        => await Set.ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TEntity>> FindByAsync(
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken = default)
        => await Set.Where(predicate).ToListAsync(cancellationToken);

    public async Task<TEntity?> FindOneByAsync(
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken = default)
        => await Set.FirstOrDefaultAsync(predicate, cancellationToken);

    public async Task<int> CountAsync(
        Expression<Func<TEntity, bool>>? predicate = null,
        CancellationToken cancellationToken = default)
        => predicate is null
            ? await Set.CountAsync(cancellationToken)
            : await Set.CountAsync(predicate, cancellationToken);

    public IQueryable<TEntity> CreateQueryBuilder() => Set.AsQueryable();

    public void Add(TEntity entity) => em.Persist(entity);

    public void Remove(TEntity entity) => em.Remove(entity);
}