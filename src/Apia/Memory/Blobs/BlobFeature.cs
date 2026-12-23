using Apia.Identity;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Revisions;
using Apia.Memory.Store;
using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Blobs;

/// <summary>
/// The feature of raw data beside an entity, which is saved and read as <see cref="IBlob{TDetails}"/> under the id of
/// its details.
/// </summary>
public sealed class BlobFeature : IFeature
{
    private readonly Func<IContents, IContents> memoryContentsAsKept;

    /// <summary>The feature of blobs whose raw data lies in the contents of the memory.</summary>
    public BlobFeature() : this(memoryContents => memoryContents) { }

    /// <summary>The feature of blobs whose raw data lies in the given contents.</summary>
    public BlobFeature(IContents contents) : this(_ => contents) { }

    private BlobFeature(Func<IContents, IContents> memoryContentsAsKept)
    {
        this.memoryContentsAsKept = memoryContentsAsKept;
    }

    public IIdentities Identities<T>() =>
        new EmptyIdentities()
            .With<BlobLocation<T>>(location => location.Id)
            .With<Revision<BlobLocation<T>>>(revision => revision.Id);

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory, IContents contents) =>
        new BlobMemory<T>(
            memoryContentsAsKept(contents),
            new IdVerifyingIdentity<T>(identities),
            memory
        );

    public IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts) => store;
}
