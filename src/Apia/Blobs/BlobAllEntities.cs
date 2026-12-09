using Apia.Memory.Entities;

namespace Apia.Blobs;

/// <summary>All the given entities, a blob type's entities reading their details through them and their raw data from the given contents.</summary>
public sealed class BlobAllEntities(IBlobs blobs, IContents contents, IAllEntities inner) : IAllEntities
{
    public IEntities<T> Entities<T>() =>
        blobs.Type<T>()
            .Match(
                type => type.Entities(inner, contents),
                _ => inner.Entities<T>()
            );
}
