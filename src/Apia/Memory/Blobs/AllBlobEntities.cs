using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Entities;

namespace Apia.Memory.Blobs;

/// <summary>All entities of the given recall, and blobs with them.</summary>
public sealed class AllBlobEntities<TDetails>(IIdentity<TDetails> identity, IContents contents, IRecall inner)
    : IAllEntities
{
    public IEntities<T> Entities<T>() =>
        // The interface is open to any entity and this class is made for one, so the type alone links the two.
#pragma warning disable STRICT1021
        typeof(T) == typeof(IBlob<TDetails>)
            ? (IEntities<T>)Blobs()
            : inner.Entities<T>();
#pragma warning restore STRICT1021

    /// <summary>The blobs, their details and locations kept as entities of the recall.</summary>
    private IEntities<IBlob<TDetails>> Blobs() =>
        new BlobEntities<TDetails>(
            identity,
            inner.Entities<TDetails>(),
            inner.Entities<BlobLocation<TDetails>>(),
            contents
        );
}
