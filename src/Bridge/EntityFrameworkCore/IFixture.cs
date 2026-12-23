namespace Orchestra.Bridge.EntityFrameworkCore;

public interface IFixture
{
    int Order => 0;
    IEnumerable<Type> GetDependencies() => [];
    Task LoadAsync(OrchestraEntityManager em, CancellationToken cancellationToken = default);
}