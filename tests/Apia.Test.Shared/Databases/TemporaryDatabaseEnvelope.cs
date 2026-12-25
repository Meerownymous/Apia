namespace Apia.Test.Shared.Databases;

/// <summary>Temporary database made of functions.</summary>
public abstract class TemporaryDatabaseEnvelope(Action create, Action drop) : ITemporaryDatabase
{
    public TemporaryDatabaseEnvelope(ITemporaryDatabase inner) : this(inner.Create, inner.Drop) { }

    public void Create() => create();

    public void Drop() => drop();
}
