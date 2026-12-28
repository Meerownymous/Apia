using Xunit;

namespace Apia.Test.Shared.Databases;

/// <summary>Postgres server that APIA_POSTGRES_CONNECTION names.</summary>
public sealed class PostgresServer : IServer
{
    public string ConnectionString() =>
        ConnectionOrSkip(
            new EnvironmentVariables()
                .GetValueOrDefault("APIA_POSTGRES_CONNECTION", "")
        );

    private static string ConnectionOrSkip(string connectionString) =>
        connectionString.Length == 0
            ? throw new SkipException(
                "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available to "
                + "run against"
            )
            : connectionString;
}
