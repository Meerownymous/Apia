using Npgsql;

namespace Apia.Test.Shared.Databases;

/// <summary>
/// A Postgres database of one test run, made on the server the environment variable names and named by that variable
/// until it is dropped. Where the variable is unset, the run goes without one.
/// </summary>
public sealed class TemporaryPostgresDatabase(string variable) : ITemporaryDatabase
{
    private readonly Lazy<string> server = new(() => Environment.GetEnvironmentVariable(variable) ?? string.Empty);
    private readonly Lazy<string> name = new(() => $"apia_run_{Guid.NewGuid():N}");

    public void Create()
    {
        Execute($"create database {name.Value}");
        Environment.SetEnvironmentVariable(
            variable,
            server.Value.Length == 0
                ? string.Empty
                : new NpgsqlConnectionStringBuilder(server.Value) { Database = name.Value }.ConnectionString
        );
    }

    public void Drop()
    {
        Environment.SetEnvironmentVariable(variable, server.Value);
        Execute($"drop database if exists {name.Value} with (force)");
    }

    private void Execute(string statement)
    {
        if (server.Value.Length > 0)
        {
            using var source = NpgsqlDataSource.Create(
                new NpgsqlConnectionStringBuilder(server.Value) { Pooling = false }
            );
            using var command = source.CreateCommand(statement);
            command.ExecuteNonQuery();
        }
    }
}
