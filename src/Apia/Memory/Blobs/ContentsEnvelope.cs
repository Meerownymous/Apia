namespace Apia.Memory.Blobs;

/// <summary>Contents made of functions.</summary>
public abstract class ContentsEnvelope(
    Func<Guid, Stream, Task> write,
    Func<Guid, Task<Stream>> locationAsStream,
    Func<Guid, AwaitedSize, IUpload> locationAsUpload,
    Func<IReadOnlyCollection<Guid>, Task> remove
)
    : IContents
{
    /// <summary>Contents that behave as the given ones.</summary>
    public ContentsEnvelope(IContents inner) : this(inner.Write, inner.Stream, inner.Upload, inner.Remove) { }

    public Task Write(Guid location, Stream raw) => write(location, raw);

    public Task<Stream> Stream(Guid location) => locationAsStream(location);

    public IUpload Upload(Guid location, AwaitedSize size) => locationAsUpload(location, size);

    public Task Remove(IReadOnlyCollection<Guid> locations) => remove(locations);
}
