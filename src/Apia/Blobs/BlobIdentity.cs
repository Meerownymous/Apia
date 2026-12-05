using Apia.Identity;

namespace Apia.Blobs;

/// <summary>The id a blob carries.</summary>
public sealed class BlobIdentity<TDetails> : IIdentity<Blob<TDetails>>
{
    public Guid Of(Blob<TDetails> entity) => entity.Id;
}
