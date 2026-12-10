namespace Apia.Memory.Blobs;

/// <summary>Raw data that streams as the given lambda or content does.</summary>
public abstract class ContentEnvelope(Func<Task<Stream>> inner) : IContent
{
    /// <summary>The raw data the given content streams.</summary>
    public ContentEnvelope(IContent inner) : this(inner.Stream) { }

    public Task<Stream> Stream() => inner();
}
