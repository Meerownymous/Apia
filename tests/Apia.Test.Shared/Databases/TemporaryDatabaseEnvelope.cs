namespace Apia.Test.Shared.Databases;

/// <summary>A test database that is created and dropped as the one given.</summary>
public abstract class TemporaryDatabaseEnvelope : ITemporaryDatabase
{
    private readonly ITemporaryDatabase inner;

    /// <summary>The test database that is created and dropped as the one given.</summary>
    public TemporaryDatabaseEnvelope(ITemporaryDatabase inner) => this.inner = inner;

    public void Create() => inner.Create();

    public void Drop() => inner.Drop();
}
