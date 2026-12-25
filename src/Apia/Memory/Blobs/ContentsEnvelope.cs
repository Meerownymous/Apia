namespace Apia.Memory.Blobs;

/// <summary>Contents that write, read and remove through the given functions.</summary>
public abstract class ContentsEnvelope(
    Func<Guid, Stream, Task> write,
    Func<Guid, Task<Stream>> locationAsStream,
    Func<IReadOnlyCollection<Guid>, Task> remove
)
    : IContents
{
    /// <summary>The contents that behave as the given ones.</summary>
    public ContentsEnvelope(IContents inner) : this(inner.Write, inner.Stream, inner.Remove) { }

    public Task Write(Guid location, Stream raw) => write(location, raw);

    public Task<Stream> Stream(Guid location) => locationAsStream(location);

    public Task Remove(IReadOnlyCollection<Guid> locations) => remove(locations);
}
