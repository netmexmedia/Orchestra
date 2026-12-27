using Microsoft.EntityFrameworkCore;
using Orchestra.Bridge.EntityFrameworkCore.Exception;

namespace Orchestra.Bridge.EntityFrameworkCore.Fixture;

public class FixtureLoader(OrchestraEntityManager em, IEnumerable<IFixture> fixtures)
{
    public async Task<IReadOnlyList<IFixture>> LoadAllAsync(bool purge = false, CancellationToken cancellationToken = default)
    {
        if (purge)
        {
            foreach (var entityType in em.Model.GetEntityTypes())
            {
                var tableName = entityType.GetTableName();
                if (!string.IsNullOrWhiteSpace(tableName))
                {
                    var safeTable = tableName.Replace("\"", "\"\"");
                    var sql = $"DELETE FROM \"{safeTable}\";";
                    #pragma warning disable EF1002
                    await em.Database.ExecuteSqlRawAsync(sql, cancellationToken);
                    #pragma warning restore EF1002
                }
            }
        }

        var ordered = SortFixtures(fixtures);

        foreach (var fixture in ordered)
        {
            await fixture.LoadAsync(em, cancellationToken);
            await em.FlushAsync(cancellationToken);
        }

        return ordered;
    }

    private static List<IFixture> SortFixtures(IEnumerable<IFixture> rawFixtures)
    {
        var byType = rawFixtures.OrderBy(f => f.Order).ToDictionary(f => f.GetType());
        var sorted = new List<IFixture>();
        var visited = new HashSet<Type>();
        var visiting = new HashSet<Type>();

        void Visit(IFixture fixture)
        {
            var type = fixture.GetType();
            if (visited.Contains(type)) return;
            if (!visiting.Add(type))
                throw new EntityFrameworkBridgeException($"Circular fixture dependency detected involving \"{type.Name}\".");

            foreach (var depType in fixture.GetDependencies())
            {
                if (byType.TryGetValue(depType, out var depFixture))
                    Visit(depFixture);
            }

            visiting.Remove(type);
            visited.Add(type);
            sorted.Add(fixture);
        }

        foreach (var fixture in byType.Values)
            Visit(fixture);

        return sorted;
    }
}
