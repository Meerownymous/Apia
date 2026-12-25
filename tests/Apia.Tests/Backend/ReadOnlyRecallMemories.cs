using Apia.Test.Shared.Databases;
using Marten;
using Npgsql;

namespace Apia.Tests.Backend;

/// <summary>Memories on a Postgres server, whose recall uses connections that can only read.</summary>
public sealed class ReadOnlyRecallMemories(IServer server) : FreshMemoriesEnvelope(
    new FreshPostgresMemories(
        server,
        documents => ReadOnlyDocuments(server, documents)
    )
)
{
    private const int RECALL_POOL_SIZE = 4;

    /// <summary>
    /// Marten store with the mapping and schema of the given one, but connections that can only read.
    /// </summary>
    private static IDocumentStore ReadOnlyDocuments(IServer server, IDocumentStore documents) =>
        DocumentStore.For(options =>
        {
            options.Connection(
                new NpgsqlConnectionStringBuilder(server.ConnectionString())
                {
                    // A replica accepts no writes, so the transactions of these connections refuse them too.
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
