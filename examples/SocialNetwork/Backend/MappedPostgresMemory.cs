using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Marten;
using Npgsql;

namespace SocialNetwork.Backend;

/// <summary>A memory of the blueprint in a Postgres schema, its documents under the ids and the indexes that the mapping states.</summary>
public sealed class MappedPostgresMemory(
    string connection,
    string schema,
    IBlueprint blueprint,
    Action<StoreOptions> mapping
)
    : MemoryEnvelope(() =>
        new PostgresMemory(
            Documents(connection, schema, mapping),
            new EmptyWarps(),
            new ProcessGuard(
                new SemaphoreSlim(MAX_POOL_SIZE, MAX_POOL_SIZE)
            ),
            blueprint
        )
    )
{
    private const int MAX_POOL_SIZE = 12;
    private const int MAX_PREPARED_STATEMENTS = 32;

    /// <summary>The documents of the schema.</summary>
    private static IDocumentStore Documents(string connection, string schema, Action<StoreOptions> mapping) =>
        DocumentStore.For(options =>
        {
            options.Connection(
                new NpgsqlConnectionStringBuilder(connection)
                {
                    MaxPoolSize = MAX_POOL_SIZE,
                    MaxAutoPrepare = MAX_PREPARED_STATEMENTS
                }.ConnectionString
            );
            options.DatabaseSchemaName = schema;
            mapping(options);
        });
}
