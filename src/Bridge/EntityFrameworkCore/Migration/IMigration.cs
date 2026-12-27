namespace Orchestra.Bridge.EntityFrameworkCore.Migration;

public interface IMigration
{
    string Version { get; }
    string Description => string.Empty;
    Task ExecuteUpAsync(OrchestraEntityManager em, CancellationToken cancellationToken = default);
    Task ExecuteDownAsync(OrchestraEntityManager em, CancellationToken cancellationToken = default);
}