namespace Apia.Memory.Blobs;

/// <summary>Contents made of functions.</summary>
public abstract class ContentsEnvelope(
    Func<Guid, Stream, Task> write,
    Func<Guid, Stream, long, long, Task> writePiece,
    Func<Guid, Task<Stream>> locationAsRawData,
    Func<IReadOnlyCollection<Guid>, Task> remove
)
    : IContents
{
    /// <summary>Contents that only take whole raw data.</summary>
    public ContentsEnvelope(
        Func<Guid, Stream, Task> write,
        Func<Guid, Task<Stream>> locationAsRawData,
        Func<IReadOnlyCollection<Guid>, Task> remove
    )
        : this(
            write,
            (_, _, _, _) => throw new NotSupportedException("These contents take no piece. Save it through a branch."),
            locationAsRawData,
            remove
        )
    {
    }

    /// <summary>Contents that behave as the given ones.</summary>
    public ContentsEnvelope(IContents inner) : this(inner.Write, inner.WritePiece, inner.RawData, inner.Remove) { }

    public Task Write(Guid location, Stream raw) => write(location, raw);

    public Task WritePiece(Guid location, Stream raw, long from, long blobSizeBytes) =>
        writePiece(location, raw, from, blobSizeBytes);

    public Task<Stream> RawData(Guid location) => locationAsRawData(location);

    public Task Remove(IReadOnlyCollection<Guid> locations) => remove(locations);
}
