using Apia.Test.Shared.Databases;
using Npgsql;
using Xunit;

namespace Apia.Tests.Databases;

public sealed class TemporaryPostgresDatabaseTests
{
    [SkippableFact]
    public void IsReachableOnceCreated()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var variable = $"APIA_{Guid.NewGuid():N}";
        Environment.SetEnvironmentVariable(variable, connection);
        var database = new TemporaryPostgresDatabase(variable);
        database.Create();
        using var source = NpgsqlDataSource.Create(
            $"{Environment.GetEnvironmentVariable(variable)};Pooling=false"
        );
        using var command = source.CreateCommand("select current_database()");
        var databaseName = command.ExecuteScalar();
        database.Drop();

        Assert.StartsWith("apia_run_", $"{databaseName}");
    }

    [SkippableFact]
    public void IsGoneOnceDropped()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set");
        var variable = $"APIA_{Guid.NewGuid():N}";
        Environment.SetEnvironmentVariable(variable, connection);
        var database = new TemporaryPostgresDatabase(variable);
        database.Create();
        var databaseName = new NpgsqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable(variable)
        ).Database;
        database.Drop();
        using var source = NpgsqlDataSource.Create($"{connection};Pooling=false");
        using var command = source.CreateCommand($"select count(*) from pg_database where datname = '{databaseName}'");

        Assert.Equal(0L, command.ExecuteScalar());
    }

    [Fact]
    public void NamesServerAgainOnceDropped()
    {
        var variable = $"APIA_{Guid.NewGuid():N}";
        var database = new TemporaryPostgresDatabase(variable);
        database.Create();
        database.Drop();

        Assert.Empty(
            Environment.GetEnvironmentVariable(variable) ?? string.Empty
        );
    }
}
