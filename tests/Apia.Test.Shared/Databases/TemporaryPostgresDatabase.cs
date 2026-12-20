using Npgsql;

namespace Apia.Test.Shared.Databases;

/// <summary>
/// A Postgres database that the given environment variable names from its creation to its drop; unset, nothing is
/// created.
/// </summary>
public sealed class TemporaryPostgresDatabase : TemporaryDatabaseEnvelope
{
    /// <summary>A database of a name of its own, on the server that the variable names.</summary>
    public TemporaryPostgresDatabase(string variable)
        : this(
            variable,
            new Lazy<string>(() =>
                Server(
                    Environment.GetEnvironmentVariable(variable)
                )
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

    /// <summary>The server the variable names, empty where it is not set.</summary>
    private static string Server(string? server) =>
        // Environment answers null for a variable that is not set.
#pragma warning disable STRICT1016
        server == null ? string.Empty : server;
#pragma warning restore STRICT1016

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
