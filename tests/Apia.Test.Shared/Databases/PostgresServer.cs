using Xunit;

namespace Apia.Test.Shared.Databases;

/// <summary>The Postgres server that APIA_POSTGRES_CONNECTION names.</summary>
public sealed class PostgresServer : IServer
{
    public string ConnectionString() =>
        ConnectionString(
            Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION")
        );

    /// <summary>The connection string the variable holds; unset or empty, it skips the test.</summary>
    private static string ConnectionString(string? connectionString) =>
        // Environment answers null for a variable that is not set.
#pragma warning disable STRICT1016
        connectionString == null || connectionString.Length == 0
            ? throw new SkipException(
                "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available to run against"
            )
            : connectionString;
#pragma warning restore STRICT1016
}
