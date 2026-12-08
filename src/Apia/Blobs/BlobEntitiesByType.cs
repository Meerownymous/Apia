using Apia.Memory.Entities;

namespace Apia.Blobs;

/// <summary>The given entities by type, a blob type's entities reading their details through them and their raw data from the given contents.</summary>
public sealed class BlobEntitiesByType(IBlobs blobs, IContents contents, IEntitiesByType inner) : IEntitiesByType
{
    public IEntities<T> Entities<T>() =>
        blobs.Type<T>()
            .Match(
                type => type.Entities(inner, contents),
                _ => inner.Entities<T>()
            );
}
