using Apia.Test.Shared.Databases;
using Npgsql;
using Xunit;

namespace Apia.Tests.Databases;

public sealed class TemporaryPostgresDatabaseTests
{
    [SkippableFact]
    public void IsReachableOnceCreated()
    {
        var variable = $"APIA_{Guid.NewGuid():N}";
        Environment.SetEnvironmentVariable(
            variable,
            new PostgresServer()
                .ConnectionString()
        );
        var database = new TemporaryPostgresDatabase(variable);
        database.Create();
        using var source = NpgsqlDataSource.Create(
            $"{new EnvironmentVariables().GetValueOrDefault(variable, "")};Pooling=false"
        );
        using var command = source.CreateCommand("select current_database()");
        var databaseName = command.ExecuteScalar();
        database.Drop();

        Assert.StartsWith("apia_run_", $"{databaseName}");
    }

    [SkippableFact]
    public void IsGoneOnceDropped()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var variable = $"APIA_{Guid.NewGuid():N}";
        Environment.SetEnvironmentVariable(variable, connection);
        var database = new TemporaryPostgresDatabase(variable);
        database.Create();
        var databaseName = new NpgsqlConnectionStringBuilder(
            new EnvironmentVariables()
                .GetValueOrDefault(variable, "")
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
            new EnvironmentVariables()
                .GetValueOrDefault(variable, "")
        );
    }
}
