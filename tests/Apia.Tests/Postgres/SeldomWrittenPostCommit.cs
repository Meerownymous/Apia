using Apia.Memory.Blobs;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Tests.Identity;
using Marten;

namespace Apia.Tests.Postgres;

/// <summary>The commit of a Postgres memory of seldom written posts into the given Marten store.</summary>
public sealed class SeldomWrittenPostCommit : CommitEnvelope
{
    /// <summary>The commit into the Marten store, with no store added to those of Postgres.</summary>
    public SeldomWrittenPostCommit(IDocumentStore documents)
        : this(documents, new EmptyChangeStagingStores<IDocumentSession>())
    {
    }

    /// <summary>The commit into the Marten store, through the added stores where they keep the entity.</summary>
    public SeldomWrittenPostCommit(IDocumentStore documents, IChangeStagingStores<IDocumentSession> changeStagingStores)
        : this(
            documents,
            changeStagingStores,
            new PostgresCountTable(documents)
        )
    {
    }

    // The table that the commit creates is the one it raises in, so the raise sees it standing.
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
