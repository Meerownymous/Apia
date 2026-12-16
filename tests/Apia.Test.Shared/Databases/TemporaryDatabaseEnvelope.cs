namespace Apia.Test.Shared.Databases;

/// <summary>A temporary database that the given functions create and drop.</summary>
public abstract class TemporaryDatabaseEnvelope(Action create, Action drop) : ITemporaryDatabase
{
    /// <summary>The temporary database that is created and dropped as the one given.</summary>
    public TemporaryDatabaseEnvelope(ITemporaryDatabase inner) : this(inner.Create, inner.Drop) { }

    public void Create() => create();

    public void Drop() => drop();
}
