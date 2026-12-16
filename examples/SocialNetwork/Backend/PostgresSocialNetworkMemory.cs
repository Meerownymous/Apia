using Apia.Memory;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Marten;
using Npgsql;
using SocialNetwork.Discussion.UseCases.Likes;

namespace SocialNetwork.Backend;

/// <summary>The social network in a Postgres schema, which keeps a like count for each post.</summary>
public sealed class PostgresSocialNetworkMemory : MemoryEnvelope
{
    /// <summary>The table that keeps the like count of each post.</summary>
    private const string LIKE_COUNT_TABLE = "like_count";

    /// <summary>The social network in a schema of a Postgres database, with its own warps.</summary>
    public PostgresSocialNetworkMemory(string connection, string schema)
        : this(
            connection,
            schema,
            new PostgresSocialNetworkWarps(connection, schema)
        )
    {
    }

    /// <summary>The social network in a schema of a Postgres database, whose queries the warps answer.</summary>
    public PostgresSocialNetworkMemory(string connection, string schema, IWarps warps)
        : this(
            connection,
            schema,
            warps,
            new Lazy<Task>(() => SchemaAndLikeCountTableCreation(connection, schema))
        )
    {
    }

    /// <summary>The social network in a schema, whose like count table is made once.</summary>
    private PostgresSocialNetworkMemory(string connection, string schema, IWarps warps, Lazy<Task> likeCountTableCreation)
        : base(
            new PostgresMemory(
                connection,
                schema,
                _ => warps,
                new EmptyChangeStagingStores<IDocumentSession>()
                    .With(
                        session =>
                            new LikeCountingStore(
                                session,
                                $"{schema}.{LIKE_COUNT_TABLE}",
                                likeCountTableCreation,
                                new PostgresStore<Like>(
                                    session,
                                    new LikeIdentity()
                                )
                            )
                    ),
                new SocialNetworkBlueprint()
            )
        )
    {
    }

    /// <summary>The creation of the schema and of its like count table, wherever either is absent.</summary>
    private static async Task SchemaAndLikeCountTableCreation(string connection, string schema)
    {
        await using var database = new NpgsqlConnection(connection);
        await database.OpenAsync();
        foreach (var commandText in new[]
            {
                $"create schema if not exists {schema}",
                $"create table if not exists {schema}.{LIKE_COUNT_TABLE} (post_id uuid primary key, likes integer not null)"
            }
        )
            try
            {
                await using var command = new NpgsqlCommand(commandText, database);
                await command.ExecuteNonQueryAsync();
            }
            // Another process creating the same at once leaves it created.
            catch (PostgresException exception) when (ExistsAlready(exception))
            {
            }
    }

    /// <summary>Whether the exception reports that the schema or the table exists.</summary>
    private static bool ExistsAlready(PostgresException exception) =>
        exception.SqlState is PostgresErrorCodes.UniqueViolation
            or PostgresErrorCodes.DuplicateTable
            or PostgresErrorCodes.DuplicateSchema;
}
