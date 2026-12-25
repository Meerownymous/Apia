namespace Apia.Test.Shared.Databases;

/// <summary>A database server, known by its connection string.</summary>
public interface IServer
{
    /// <summary>Connection string of the server.</summary>
    // Throws SkipException if there is no server.
    string ConnectionString();
}
