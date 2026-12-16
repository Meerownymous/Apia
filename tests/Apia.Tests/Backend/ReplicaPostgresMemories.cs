using Marten;
using Npgsql;

namespace Apia.Tests.Backend;

/// <summary>
/// Memories in Postgres at the given connection, whose recall reads through connections that only read, as a replica
/// does.
/// </summary>
public sealed class ReplicaPostgresMemories(string connection) : FreshMemoriesEnvelope(
    new FreshPostgresMemories(
        connection,
        documents => ReadOnlyDocuments(connection, documents)
    )
)
{
    /// <summary>The connections of the recall's pool at most.</summary>
    private const int RECALL_POOL_SIZE = 4;

    /// <summary>A Marten store that maps what the other maps, over its schema, through connections that only read.</summary>
    private static IDocumentStore ReadOnlyDocuments(string connection, IDocumentStore documents) =>
        DocumentStore.For(options =>
        {
            options.Connection(
                new NpgsqlConnectionStringBuilder(connection)
                {
                    // A replica takes no write, and every transaction of these connections refuses one too.
                    Options = "-c default_transaction_read_only=on",
                    MaxPoolSize = RECALL_POOL_SIZE,
                    ConnectionIdleLifetime = 1,
                    ConnectionPruningInterval = 1
                }.ConnectionString
            );
            options.DatabaseSchemaName = documents.Options.DatabaseSchemaName;
            foreach (var mapped in documents.Options.AllKnownDocumentTypes())
                options.RegisterDocumentType(mapped.DocumentType);
            options.Policies.ForAllDocuments(mapping =>
                mapping.IdMember = documents.Options.FindOrResolveDocumentType(mapping.DocumentType)
                    .IdMember
            );
        });
}
