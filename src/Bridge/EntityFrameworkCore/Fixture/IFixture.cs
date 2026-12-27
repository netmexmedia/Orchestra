namespace Orchestra.Bridge.EntityFrameworkCore.Fixture;

public interface IFixture
{
    int Order => 0;
    IEnumerable<Type> GetDependencies() => [];
    Task LoadAsync(OrchestraEntityManager em, CancellationToken cancellationToken = default);
}