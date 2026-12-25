using Xunit;

namespace Apia.Test.Shared.Databases;

/// <summary>The Postgres server that APIA_POSTGRES_CONNECTION names.</summary>
public sealed class PostgresServer : IServer
{
    public string ConnectionString() =>
        ConnectionString(
            new EnvironmentVariables()
                .GetValueOrDefault("APIA_POSTGRES_CONNECTION", "")
        );

    /// <summary>The connection string the variable holds; empty, it skips the test.</summary>
    private static string ConnectionString(string connectionString) =>
        connectionString.Length == 0
            ? throw new SkipException(
                "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available to "
                + "run against"
            )
            : connectionString;
}
