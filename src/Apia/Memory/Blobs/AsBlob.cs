namespace Apia.Memory.Blobs;

/// <summary>A blob of the given details, whose raw data is the given content's.</summary>
public sealed class AsBlob<TDetails>(TDetails details, IContent content) : IBlob<TDetails>
{
    public TDetails Details() => details;

    public Task<Stream> Stream() => content.Stream();
}
