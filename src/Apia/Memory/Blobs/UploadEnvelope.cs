namespace Apia.Memory.Blobs;

/// <summary>Upload made of functions.</summary>
public abstract class UploadEnvelope(
    Func<Task> begin,
    Func<int, Stream, Task> writePart,
    Func<IAsyncEnumerable<ArrivedPart>> arrivedParts,
    Func<Task> complete
)
    : IUpload
{
    /// <summary>Upload that behaves like the given one.</summary>
    public UploadEnvelope(IUpload inner) : this(inner.Begin, inner.WritePart, inner.ArrivedParts, inner.Complete) { }

    public Task Begin() => begin();

    public Task WritePart(int part, Stream raw) => writePart(part, raw);

    public IAsyncEnumerable<ArrivedPart> ArrivedParts() => arrivedParts();

    public Task Complete() => complete();
}
