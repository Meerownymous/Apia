namespace Apia.Memory.Blobs;

/// <summary>Blob made of functions.</summary>
public abstract class BlobEnvelope<TDetails>(
    Func<TDetails> details,
    Func<Task<Stream>> stream,
    Func<int, Stream, Task> writePart,
    Func<IAsyncEnumerable<int>> arrivedParts,
    Func<Task<Guid>> location
)
    : IBlob<TDetails>
{
    /// <summary>Blob that isn't saved yet, so it takes no parts and has no location.</summary>
    public BlobEnvelope(Func<TDetails> details, Func<Task<Stream>> stream)
        : this(
            details,
            stream,
            (_, _) => throw UnsavedBlobException(),
            () => throw UnsavedBlobException(),
            () => throw UnsavedBlobException()
        )
    {
    }

    /// <summary>Blob that behaves like the given one.</summary>
    public BlobEnvelope(IBlob<TDetails> inner)
        : this(inner.Details, inner.Stream, inner.WritePart, inner.ArrivedParts, inner.Location)
    {
    }

    public TDetails Details() => details();

    public Task<Stream> Stream() => stream();

    public Task WritePart(int part, Stream raw) => writePart(part, raw);

    public IAsyncEnumerable<int> ArrivedParts() => arrivedParts();

    public Task<Guid> Location() => location();

    private static InvalidOperationException UnsavedBlobException() =>
        new($"The blob of {typeof(TDetails).Name} isn't saved yet. Save it, commit, and read it from the memory.");
}
