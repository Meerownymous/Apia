namespace Apia.Memory.Blobs;

/// <summary>Contents that answer as the given functions do.</summary>
public abstract class ContentsEnvelope(
    Func<Guid, Stream, Task> write,
    Func<Guid, Task<Stream>> locationAsStream,
    Func<IReadOnlyCollection<Guid>, Task> remove
)
    : IContents
{
    /// <summary>The contents that answer as the ones given.</summary>
    public ContentsEnvelope(IContents inner) : this(inner.Write, inner.Stream, inner.Remove) { }

    public Task Write(Guid location, Stream raw) => write(location, raw);

    public Task<Stream> Stream(Guid location) => locationAsStream(location);

    public Task Remove(IReadOnlyCollection<Guid> locations) => remove(locations);
}
