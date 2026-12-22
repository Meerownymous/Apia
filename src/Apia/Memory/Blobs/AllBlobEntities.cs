using Apia.Identity;
using Apia.Kinds;
using Apia.Memory;
using Apia.Memory.Entities;

namespace Apia.Memory.Blobs;

/// <summary>All entities of the given recall, and blobs with them.</summary>
public sealed class AllBlobEntities<TDetails>(IIdentity<TDetails> identity, IContents contents, IRecall inner)
    : IAllEntities
{
    private readonly PresetKindValues<Lazy<IEntities<IBlob<TDetails>>>> entities = new(
        new Lazy<IEntities<IBlob<TDetails>>>(() =>
            new BlobEntities<TDetails>(
                identity,
                inner.Entities<TDetails>(),
                inner.Entities<BlobLocation<TDetails>>(),
                contents
            )
        )
    );

    public IEntities<T> Entities<T>() =>
        entities.Value(
            inner,
            static others => new Lazy<IEntities<T>>(others.Entities<T>)
        ).Value;
}
