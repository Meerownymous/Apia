namespace Apia.Test.Shared.Databases;

/// <summary>Postgres server that APIA_POSTGRES_CONNECTION names.</summary>
public sealed class PostgresServer : IServer
{
    public string ConnectionString() =>
        new EnvironmentServer("Postgres", "APIA_POSTGRES_CONNECTION")
            .ConnectionString();
}
