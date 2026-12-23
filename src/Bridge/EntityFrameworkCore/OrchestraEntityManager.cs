using System.Reflection;
using Microsoft.EntityFrameworkCore;

namespace Orchestra.Bridge.EntityFrameworkCore;

public class OrchestraEntityManager(DbContextOptions options, params Assembly[] entityAssemblies) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var assemblies = entityAssemblies.Length > 0
            ? entityAssemblies
            : [Assembly.GetEntryAssembly()!];

        var entityTypes = assemblies
            .SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.GetCustomAttribute<EntityAttribute>() is not null);

        foreach (var clrType in entityTypes)
        {
            var entityAttr = clrType.GetCustomAttribute<EntityAttribute>()!;
            var entityBuilder = modelBuilder.Entity(clrType);

            if (!string.IsNullOrWhiteSpace(entityAttr.TableName))
            {
                entityBuilder.ToTable(entityAttr.TableName);
            }

            var keyNames = new List<string>();

            foreach (var prop in clrType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (prop.GetCustomAttribute<IdAttribute>() is not null)
                {
                    keyNames.Add(prop.Name);
                    var propBuilder = entityBuilder.Property(prop.Name);
                    if (prop.GetCustomAttribute<GeneratedValueAttribute>() is not null)
                    {
                        propBuilder.ValueGeneratedOnAdd();
                    }
                }

                if (prop.GetCustomAttribute<ColumnAttribute>() is { } colAttr)
                {
                    var propBuilder = entityBuilder.Property(prop.Name);

                    if (!string.IsNullOrWhiteSpace(colAttr.Name))
                        propBuilder.HasColumnName(colAttr.Name);

                    if (colAttr.Length > 0)
                        propBuilder.HasMaxLength(colAttr.Length);

                    propBuilder.IsRequired(!colAttr.Nullable);

                    if (colAttr.Unique)
                        entityBuilder.HasIndex(prop.Name).IsUnique();
                }
            }

            if (keyNames.Count > 0)
            {
                entityBuilder.HasKey(keyNames.ToArray());
            }
        }
    }

    // --- Doctrine-Style EntityManager Methods ---

    public void Persist(object entity)
    {
        if (Entry(entity).State == EntityState.Detached)
            Add(entity);
    }

    public new void Remove(object entity) => base.Remove(entity);

    public Task<int> FlushAsync(CancellationToken cancellationToken = default)
        => SaveChangesAsync(cancellationToken);

    public IQueryable<TEntity> GetRepository<TEntity>() where TEntity : class
        => Set<TEntity>();
}