using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orchestra.Bridge.EntityFrameworkCore.Attribute;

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
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.GetCustomAttribute<EntityAttribute>() is not null)
            .Distinct()
            .ToList();

        var configuredManyToMany = new HashSet<string>(StringComparer.Ordinal);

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

                ConfigureRelationships(modelBuilder, entityBuilder, clrType, prop, configuredManyToMany);
            }

            if (keyNames.Count > 0)
            {
                entityBuilder.HasKey(keyNames.ToArray());
            }
        }
    }

        private static void ConfigureRelationships(
        ModelBuilder modelBuilder,
        EntityTypeBuilder entityBuilder,
        Type clrType,
        PropertyInfo prop,
        HashSet<string> configuredManyToMany)
    {
        if (prop.GetCustomAttribute<ManyToOneAttribute>() is { } manyToOne)
        {
            var joinCol = prop.GetCustomAttribute<JoinColumnAttribute>();
            var fkPropName = ResolveForeignKeyPropertyName(clrType, prop, joinCol);

            var fkBuilder = entityBuilder.Property(typeof(int?), fkPropName);
            if (!string.IsNullOrWhiteSpace(joinCol?.Name))
                fkBuilder.HasColumnName(joinCol.Name);

            var navBuilder = entityBuilder.HasOne(prop.PropertyType, prop.Name);
            var collectionBuilder = !string.IsNullOrWhiteSpace(manyToOne.InversedBy)
                ? navBuilder.WithMany(manyToOne.InversedBy)
                : navBuilder.WithMany();

            collectionBuilder
                .HasForeignKey(fkPropName)
                .IsRequired(joinCol is not null && !joinCol.Nullable)
                .OnDelete(manyToOne.OnDelete);
        }

        if (prop.GetCustomAttribute<OneToManyAttribute>() is { } oneToMany)
        {
            var elementType = GetCollectionElementType(prop.PropertyType);
            if (elementType is null)
                return;

            var targetProp = elementType.GetProperty(oneToMany.MappedBy, BindingFlags.Public | BindingFlags.Instance);
            if (targetProp?.GetCustomAttribute<ManyToOneAttribute>() is null)
            {
                entityBuilder
                    .HasMany(elementType, prop.Name)
                    .WithOne(oneToMany.MappedBy)
                    .OnDelete(oneToMany.OnDelete);
            }
        }

        if (prop.GetCustomAttribute<OneToOneAttribute>() is { } oneToOne)
        {
            // In Doctrine/Symfony, mappedBy is always the inverse side; owning side has no mappedBy
            if (!string.IsNullOrWhiteSpace(oneToOne.MappedBy))
                return;

            var joinCol = prop.GetCustomAttribute<JoinColumnAttribute>();
            var fkPropName = ResolveForeignKeyPropertyName(clrType, prop, joinCol);
            var fkBuilder = entityBuilder.Property(typeof(int?), fkPropName);
            if (!string.IsNullOrWhiteSpace(joinCol?.Name))
                fkBuilder.HasColumnName(joinCol.Name);

            var navBuilder = entityBuilder.HasOne(prop.PropertyType, prop.Name);
            var oneToOneBuilder = !string.IsNullOrWhiteSpace(oneToOne.InversedBy)
                ? navBuilder.WithOne(oneToOne.InversedBy)
                : navBuilder.WithOne();

            oneToOneBuilder
                .HasForeignKey(clrType, fkPropName)
                .IsRequired(joinCol is not null && !joinCol.Nullable)
                .OnDelete(oneToOne.OnDelete);
        }

        if (prop.GetCustomAttribute<ManyToManyAttribute>() is { } manyToMany)
        {
            var elementType = GetCollectionElementType(prop.PropertyType);
            if (elementType is null)
                return;

            var pairKey = string.CompareOrdinal(clrType.FullName, elementType.FullName) <= 0
                ? $"{clrType.FullName}<->{elementType.FullName}"
                : $"{elementType.FullName}<->{clrType.FullName}";

            if (!configuredManyToMany.Add(pairKey))
                return;

            var inverseName = manyToMany.InversedBy ?? manyToMany.MappedBy;
            var manyBuilder = entityBuilder.HasMany(elementType, prop.Name);
            var collectionBuilder = !string.IsNullOrWhiteSpace(inverseName)
                ? manyBuilder.WithMany(inverseName)
                : manyBuilder.WithMany();

            if (!string.IsNullOrWhiteSpace(manyToMany.JoinTable))
            {
                collectionBuilder.UsingEntity(j => j.ToTable(manyToMany.JoinTable));
            }
        }
    }

    private static string ResolveForeignKeyPropertyName(Type ownerType, PropertyInfo navProp, JoinColumnAttribute? joinCol)
    {
        var conventionalName = $"{navProp.Name}Id";
        if (ownerType.GetProperty(conventionalName, BindingFlags.Public | BindingFlags.Instance) is not null)
            return conventionalName;

        if (!string.IsNullOrWhiteSpace(joinCol?.Name))
        {
            var matchingProp = ownerType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(p => p.GetCustomAttribute<ColumnAttribute>()?.Name == joinCol.Name ||
                                     p.Name.Equals(joinCol.Name, StringComparison.OrdinalIgnoreCase));
            if (matchingProp is not null)
                return matchingProp.Name;
        }

        return conventionalName;
    }

    private static Type? GetCollectionElementType(Type type)
    {
        if (type.IsArray)
            return type.GetElementType();

        if (!type.IsGenericType)
            return null;

        var iface = type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>)
            ? type
            : type.GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>));

        return iface?.GetGenericArguments()[0];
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
