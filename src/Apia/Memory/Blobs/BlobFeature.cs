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
public sealed class BlobFeature(IContents contents) : IFeature
{
    public IIdentities Identities<T>() =>
        new EmptyIdentities()
            .With<BlobLocation<T>>(location => location.Id)
            .With<Revision<BlobLocation<T>>>(revision => revision.Id);

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory) =>
        new BlobMemory<T>(
            contents,
            new IdVerifyingIdentity<T>(identities),
            memory
        );

    public IStores Imprinted<T>(IStores stores, ICountedReads reads) => stores;

    public IReadOnlyCollection<Type> CountedEntities<T>() => [];
}
