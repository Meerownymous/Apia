namespace Apia.Memory.Blobs;

/// <summary>Contents made of functions.</summary>
public abstract class ContentsEnvelope(
    Func<Guid, Stream, Task> write,
    Func<Guid, Task<Stream>> locationAsRawData,
    Func<IReadOnlyCollection<Guid>, Task> remove
)
    : IContents
{
    /// <summary>Contents that behave as the given ones.</summary>
    public ContentsEnvelope(IContents inner) : this(inner.Write, inner.RawData, inner.Remove) { }

    public Task Write(Guid location, Stream raw) => write(location, raw);

    public Task<Stream> RawData(Guid location) => locationAsRawData(location);

    public Task Remove(IReadOnlyCollection<Guid> locations) => remove(locations);
}
