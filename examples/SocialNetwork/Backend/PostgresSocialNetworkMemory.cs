using Apia.Memory;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Marten;
using Npgsql;
using SocialNetwork.Discussion.UseCases.Likes;

namespace SocialNetwork.Backend;

/// <summary>
/// The social network kept in a Postgres schema, which keeps the like count of each post and answers its feed and
/// counts by statements.
/// </summary>
public sealed class PostgresSocialNetworkMemory : MemoryEnvelope
{
    /// <summary>The table that keeps the like count of each post.</summary>
    private const string LIKE_COUNT_TABLE = "like_count";

    /// <summary>The social network in the given schema of the database at the connection string.</summary>
    public PostgresSocialNetworkMemory(string connection, string schema)
        : this(
            connection,
            schema,
            new PostgresSocialNetworkWarps(connection, schema)
        )
    {
    }

    /// <summary>The social network in the given schema, which answers queries through the warps.</summary>
    public PostgresSocialNetworkMemory(string connection, string schema, IWarps warps)
        : this(
            connection,
            schema,
            warps,
            new Lazy<Task>(() => LikeCountTableCreation(connection, schema))
        )
    {
    }

    /// <summary>The social network in the given schema, whose like count table the creation makes once.</summary>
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
    private static async Task LikeCountTableCreation(string connection, string schema)
    {
        await using var database = new NpgsqlConnection(connection);
        await database.OpenAsync();
        foreach (var statement in new[]
            {
                $"create schema if not exists {schema}",
                $"create table if not exists {schema}.{LIKE_COUNT_TABLE} (post_id uuid primary key, likes integer not null)"
            }
        )
            try
            {
                await using var command = new NpgsqlCommand(statement, database);
                await command.ExecuteNonQueryAsync();
            }
            // Another process creating the same at once leaves it created.
            catch (PostgresException exception) when (CreatedMeanwhile(exception))
            {
            }
    }

    /// <summary>Whether the exception reports that the schema or the table exists already.</summary>
    private static bool CreatedMeanwhile(PostgresException exception) =>
        exception.SqlState is PostgresErrorCodes.UniqueViolation
            or PostgresErrorCodes.DuplicateTable
            or PostgresErrorCodes.DuplicateSchema;
}
