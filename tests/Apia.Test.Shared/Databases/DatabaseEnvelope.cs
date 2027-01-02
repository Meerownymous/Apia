namespace Apia.Test.Shared.Databases;

/// <summary>Database made of functions.</summary>
public abstract class DatabaseEnvelope(Action create, Action drop) : IDatabase
{
    public DatabaseEnvelope(IDatabase inner) : this(inner.Create, inner.Drop) { }

    public void Create() => create();

    public void Drop() => drop();
}
