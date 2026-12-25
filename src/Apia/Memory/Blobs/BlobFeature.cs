using Apia.Identity;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Revisions;
using Apia.Memory.Store;
using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Blobs;

/// <summary>
/// The feature that keeps raw data beside an entity, saved and read as <see cref="IBlob{TDetails}"/>.
/// </summary>
public sealed class BlobFeature : IFeature
{
    private readonly Func<IContents, IContents> givenAsBlobContents;

    /// <summary>Blobs whose raw data the memory itself keeps.</summary>
    public BlobFeature() : this(given => given) { }

    /// <summary>Blobs whose raw data the given contents keep.</summary>
    public BlobFeature(IContents contents) : this(_ => contents) { }

    private BlobFeature(Func<IContents, IContents> givenAsBlobContents)
    {
        this.givenAsBlobContents = givenAsBlobContents;
    }

    public IIdentities Identities<T>() =>
        new EmptyIdentities()
            .With<BlobLocation<T>>(location => location.Id)
            .With<Revision<BlobLocation<T>>>(revision => revision.Id);

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory, IContents contents) =>
        new BlobMemory<T>(
            givenAsBlobContents(contents),
            new IdVerifyingIdentity<T>(identities),
            memory
        );

    public IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts) => store;
}
