using Apia.Memory.Blobs;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Tests.Identity;
using Marten;

namespace Apia.Tests.Postgres;

/// <summary>The commit of a Postgres memory whose posts are seldom written.</summary>
public sealed class SeldomWrittenPostCommit : CommitEnvelope
{
    /// <summary>The commit into this Marten store, without added stores.</summary>
    public SeldomWrittenPostCommit(IDocumentStore documents)
        : this(documents, new EmptyChangeStagingStores<IDocumentSession>())
    {
    }

    /// <summary>The commit into this Marten store, with the added stores for their entities.</summary>
    public SeldomWrittenPostCommit(IDocumentStore documents, IChangeStagingStores<IDocumentSession> changeStagingStores)
        : this(
            documents,
            changeStagingStores,
            new PostgresCountTable(documents)
        )
    {
    }

    // The commit creates the same table object that it raises the count in, so the raise knows that the table exists.
    private SeldomWrittenPostCommit(
        IDocumentStore documents, IChangeStagingStores<IDocumentSession> changeStagingStores, PostgresCountTable table
    )
        : base(
            new CountTableCreatingCommit(
                table,
                new PostgresCommit(
                    documents,
                    new ExampleIdentities(),
                    changeStagingStores,
                    new ExampleBlueprint(
                        new BlobFeature(),
                        [new SeldomWrittenFeature()]
                    ),
                    table
                )
            )
        )
    {
    }
}
