using Xunit;

namespace Apia.Test.Shared.Databases;

/// <summary>The Postgres server that APIA_POSTGRES_CONNECTION names.</summary>
public sealed class PostgresServer : IServer
{
    public string Connection() =>
        Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") is { Length: > 0 } connection
            ? connection
            : throw new SkipException(
                "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available to run against"
            );
}
