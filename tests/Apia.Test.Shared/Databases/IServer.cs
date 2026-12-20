namespace Apia.Test.Shared.Databases;

/// <summary>A database server that tests run against.</summary>
public interface IServer
{
    /// <summary>The connection string of the server, or a SkipException where there is none.</summary>
    string ConnectionString();
}
