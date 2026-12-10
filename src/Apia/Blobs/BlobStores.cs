using Apia.Memory.Store;

namespace Apia.Blobs;

/// <summary>The given stores, a blob type's store keeping its details in them and its raw data in the given contents.</summary>
public sealed class BlobStores(IBlobs blobs, IContents contents, IStagedContents staged, IStores inner) : IStores
{
    public IStore<T> Store<T>() =>
        blobs.Type<T>()
            .Match(
                type => type.Store(inner, contents, staged),
                _ => inner.Store<T>()
            );
}
