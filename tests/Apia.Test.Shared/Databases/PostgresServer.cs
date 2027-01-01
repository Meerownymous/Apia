namespace Apia.Test.Shared.Databases;

/// <summary>Postgres server that APIA_POSTGRES_CONNECTION names.</summary>
public sealed class PostgresServer()
    : ServerEnvelope(new EnvironmentServer("Postgres", "APIA_POSTGRES_CONNECTION").ConnectionString);
