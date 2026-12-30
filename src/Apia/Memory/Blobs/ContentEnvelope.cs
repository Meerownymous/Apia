namespace Apia.Memory.Blobs;

/// <summary>Raw data, streamed by the given function.</summary>
public abstract class ContentEnvelope(Func<Task<Stream>> inner) : IContent
{
    /// <summary>Content that behaves like the given one.</summary>
    public ContentEnvelope(IContent inner) : this(inner.Stream) { }

    public Task<Stream> Stream() => inner();
}
