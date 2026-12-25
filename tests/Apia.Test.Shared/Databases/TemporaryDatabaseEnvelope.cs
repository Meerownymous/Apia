namespace Apia.Test.Shared.Databases;

/// <summary>A temporary database made of the given functions.</summary>
public abstract class TemporaryDatabaseEnvelope(Action create, Action drop) : ITemporaryDatabase
{
    /// <summary>The temporary database that behaves as the given one.</summary>
    public TemporaryDatabaseEnvelope(ITemporaryDatabase inner) : this(inner.Create, inner.Drop) { }

    public void Create() => create();

    public void Drop() => drop();
}
