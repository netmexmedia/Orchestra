using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Orchestra.Bridge.EntityFrameworkCore.Attribute;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Controller.ArgumentResolver;
using Orchestra.Contracts.Routing.Exception;

namespace Orchestra.Bridge.EntityFrameworkCore;

public class EntityValueResolver(IOrchestraContainer container) : IArgumentValueResolver
{
    public bool Supports(Request request, ParameterInfo parameter)
    {
        if (!container.Has(typeof(DbContext)))
            return false;

        var db = container.Get<DbContext>();
        return db.Model.FindEntityType(parameter.ParameterType) is not null;
    }

    public object? Resolve(Request request, ParameterInfo parameter)
    {
        var db = container.Get<DbContext>();
        var entityType = db.Model.FindEntityType(parameter.ParameterType)!;
        var mapAttr = parameter.GetCustomAttribute<MapEntityAttribute>();

        // 1. Lookup by custom column (e.g., [MapEntity("slug")] -> /posts/{slug})
        if (mapAttr?.Key is not null)
        {
            var routeVal = request.Attributes.Get(mapAttr.Key)
                ?? throw new ResourceNotFoundException($"Route parameter \"{mapAttr.Key}\" missing for {parameter.ParameterType.Name}.");

            var entity = FindByProperty(db, parameter.ParameterType, mapAttr.Key, routeVal);
            return HandleResult(entity, parameter, $"{mapAttr.Key}={routeVal}");
        }

        // 2. Default lookup by Primary Key ("id" or "{entityName}Id")
        var pkProp = entityType.FindPrimaryKey()?.Properties.FirstOrDefault()
            ?? throw new InvalidOperationException($"Entity \"{parameter.ParameterType.Name}\" has no primary key.");

        var rawId = request.Attributes.Get("id")
                    ?? request.Attributes.Get(pkProp.Name)
                    ?? throw new ResourceNotFoundException($"Route parameter \"id\" missing for {parameter.ParameterType.Name}.");

        var typedId = Convert.ChangeType(rawId, pkProp.ClrType);
        var found = db.Find(parameter.ParameterType, typedId);

        return HandleResult(found, parameter, $"id={typedId}");
    }

    private static object? FindByProperty(DbContext db, Type clrType, string propertyName, object rawValue)
    {
        var prop = clrType.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase)
            ?? throw new InvalidOperationException($"Property \"{propertyName}\" not found on {clrType.Name}.");

        var typedValue = Convert.ChangeType(rawValue, prop.PropertyType);

        // Query DbSet<T> via EF.Property
        var setMethod = typeof(DbContext).GetMethod(nameof(DbContext.Set), Type.EmptyTypes)!.MakeGenericMethod(clrType);
        var queryable = (IQueryable<object>)setMethod.Invoke(db, null)!;

        return queryable.FirstOrDefault(e => Equals(EF.Property<object>(e, prop.Name), typedValue));
    }

    private static object? HandleResult(object? entity, ParameterInfo parameter, string lookupInfo)
    {
        if (entity is not null)
            return entity;

        var nullability = new NullabilityInfoContext().Create(parameter);
        if (nullability.WriteState == NullabilityState.Nullable || parameter.HasDefaultValue)
            return null;

        throw new ResourceNotFoundException($"{parameter.ParameterType.Name} not found ({lookupInfo}).");
    }
}