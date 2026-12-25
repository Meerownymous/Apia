namespace Apia.Test.Shared.Databases;

/// <summary>A database server, known by its connection string.</summary>
public interface IServer
{
    /// <summary>The connection string of the server; throws SkipException if there is no server.</summary>
    string ConnectionString();
}
