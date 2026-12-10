namespace Apia.Blobs;

/// <summary>Raw data that streams as the given lambda or content does.</summary>
public abstract class ContentEnvelope : IContent
{
    private readonly Func<Task<Stream>> inner;

    /// <summary>The raw data the given lambda opens.</summary>
    public ContentEnvelope(Func<Task<Stream>> inner) => this.inner = inner;

    /// <summary>The raw data the given content streams.</summary>
    public ContentEnvelope(IContent inner) : this(inner.Stream) { }

    public Task<Stream> Stream() => inner();
}
