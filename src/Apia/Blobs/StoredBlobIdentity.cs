using Apia.Identity;

namespace Apia.Blobs;

/// <summary>The id a blob is stored under.</summary>
public sealed class StoredBlobIdentity<TDetails> : IIdentity<StoredBlob<TDetails>>
{
    public Guid Of(StoredBlob<TDetails> entity) => entity.Id;
}
