using Apia.Memory.Blobs;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Tests.Identity;
using Marten;

namespace Apia.Tests.Postgres;

/// <summary>Commit of a Postgres memory whose posts are seldom written.</summary>
public sealed class SeldomWrittenPostCommit : CommitEnvelope
{
    /// <summary>Commit without added stores.</summary>
    public SeldomWrittenPostCommit(IDocumentStore documents)
        : this(documents, new EmptyChangeStagingStores<IDocumentSession>())
    {
    }

    /// <summary>Commit with added stores.</summary>
    public SeldomWrittenPostCommit(IDocumentStore documents, IChangeStagingStores<IDocumentSession> changeStagingStores)
        : this(
            documents,
            changeStagingStores,
            new PostgresSessionCounts(documents)
        )
    {
    }

    private SeldomWrittenPostCommit(
        IDocumentStore documents, IChangeStagingStores<IDocumentSession> changeStagingStores, PostgresSessionCounts counts
    )
        : base(
            new CountTableCreatingCommit(
                counts,
                new PostgresCommit(
                    documents,
                    new ExampleIdentities(),
                    changeStagingStores,
                    new ExampleBlueprint(
                        new BlobFeature(),
                        [new SeldomWrittenFeature()]
                    ),
                    counts
                )
            )
        )
    {
    }
}
