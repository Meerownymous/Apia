namespace Apia.Test.Shared.Databases;

/// <summary>Server made of a function.</summary>
public abstract class ServerEnvelope(Func<string> connectionString) : IServer
{
    public string ConnectionString() => connectionString();
}
