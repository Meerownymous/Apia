namespace Apia.Memory.Blobs;

/// <summary>A blob of the given details and content.</summary>
public sealed class AsBlob<TDetails>(TDetails details, IContent content) : IBlob<TDetails>
{
    public TDetails Details() => details;

    public Task<Stream> Stream() => content.Stream();
}
