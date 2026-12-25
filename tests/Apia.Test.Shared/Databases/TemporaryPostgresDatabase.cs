using Npgsql;

namespace Apia.Test.Shared.Databases;

/// <summary>
/// A temporary Postgres database, whose connection string is in an environment variable while it exists.
/// </summary>
// If the variable is not set, no database is created.
public sealed class TemporaryPostgresDatabase : TemporaryDatabaseEnvelope
{
    /// <summary>A database with a new name, on the server that the variable names.</summary>
    public TemporaryPostgresDatabase(string variable)
        : this(
            variable,
            new Lazy<string>(() =>
                new EnvironmentVariables()
                    .GetValueOrDefault(variable, "")
            ),
            new Lazy<string>(() => $"apia_run_{Guid.NewGuid():N}")
        )
    {
    }

    private TemporaryPostgresDatabase(string variable, Lazy<string> server, Lazy<string> name)
        : base(
            () =>
            {
                Execute(server.Value, $"create database {name.Value}");
                Environment.SetEnvironmentVariable(
                    variable,
                    server.Value.Length == 0
                        ? string.Empty
                        : new NpgsqlConnectionStringBuilder(server.Value) { Database = name.Value }.ConnectionString
                );
            },
            () =>
            {
                Environment.SetEnvironmentVariable(variable, server.Value);
                Execute(server.Value, $"drop database if exists {name.Value} with (force)");
            }
        )
    {
    }

    private static void Execute(string server, string statement)
    {
        if (server.Length > 0)
        {
            using var source = NpgsqlDataSource.Create(
                new NpgsqlConnectionStringBuilder(server) { Pooling = false }
            );
            using var command = source.CreateCommand(statement);
            command.ExecuteNonQuery();
        }
    }
}
