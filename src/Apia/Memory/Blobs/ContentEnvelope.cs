namespace Apia.Memory.Blobs;

/// <summary>Raw data that the given function streams.</summary>
public abstract class ContentEnvelope(Func<Task<Stream>> inner) : IContent
{
    /// <summary>The raw data of the given content.</summary>
    public ContentEnvelope(IContent inner) : this(inner.Stream) { }

    public Task<Stream> Stream() => inner();
}
