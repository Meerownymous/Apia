using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Revisions;
using Apia.Memory.Store;
using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Blobs;

/// <summary>Feature that stores raw data along with an entity, saved and read as <see cref="IBlob{TDetails}"/>.</summary>
public sealed class BlobFeature : IFeature
{
    private readonly Func<IContents, IContents> givenAsBlobContents;

    /// <summary>Raw data is kept in the memory.</summary>
    public BlobFeature() : this(given => given) { }

    /// <summary>Raw data is kept in the given contents.</summary>
    public BlobFeature(IContents contents) : this(_ => contents) { }

    private BlobFeature(Func<IContents, IContents> givenAsBlobContents)
    {
        this.givenAsBlobContents = givenAsBlobContents;
    }

    public IIdentities Identities<T>() =>
        new JoinedIdentities(
            new EntityIdentities<BlobLocation<T>>(location => location.Id),
            new EntityIdentities<Revision<BlobLocation<T>>>(revision => revision.Id),
            new EntityIdentities<BlobPiece<T>>(piece => piece.Id),
            new EntityIdentities<Revision<BlobPiece<T>>>(revision => revision.Id)
        );

    public IIndexes Indexes<T>() =>
        new EntityIndexes<BlobPiece<T>>(piece => piece.BlobId, piece => piece.ArrivedAt);

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory, IContents contents) =>
        new BlobMemory<T>(
            givenAsBlobContents(contents),
            new IdVerifyingIdentity<T>(identities),
            memory
        );

    public IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts) => store;
}
