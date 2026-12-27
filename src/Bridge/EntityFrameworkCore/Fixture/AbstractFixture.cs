namespace Orchestra.Bridge.EntityFrameworkCore.Fixture;

public abstract class AbstractFixture : IFixture
{
    public virtual int Order => 0;
    public virtual IEnumerable<Type> GetDependencies() => [];
    public abstract Task LoadAsync(OrchestraEntityManager em, CancellationToken cancellationToken = default);
}