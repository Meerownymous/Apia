namespace Apia.Test.Shared.Databases;

/// <summary>A test database that is created and dropped as the one given.</summary>
public abstract class TestDatabaseEnvelope : ITestDatabase
{
    private readonly ITestDatabase inner;

    /// <summary>The test database that is created and dropped as the one given.</summary>
    public TestDatabaseEnvelope(ITestDatabase inner) => this.inner = inner;

    public void Create() => inner.Create();

    public void Drop() => inner.Drop();
}
