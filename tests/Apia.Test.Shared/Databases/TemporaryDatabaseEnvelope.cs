namespace Apia.Test.Shared.Databases;

/// <summary>A temporary database that is created and dropped as the one given.</summary>
public abstract class TemporaryDatabaseEnvelope(ITemporaryDatabase inner) : ITemporaryDatabase
{
    public void Create() => inner.Create();

    public void Drop() => inner.Drop();
}
