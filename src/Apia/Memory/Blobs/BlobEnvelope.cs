namespace Apia.Memory.Blobs;

/// <summary>Blob made of functions.</summary>
public abstract class BlobEnvelope<TDetails>(
    Func<TDetails> details, Func<Task<Stream>> stream, Func<IContents, Guid, Task> writeTo
)
    : IBlob<TDetails>
{
    /// <summary>Blob that writes its stream to the contents.</summary>
    public BlobEnvelope(Func<TDetails> details, Func<Task<Stream>> stream) : this(details, new LambdaContent(stream)) { }

    /// <summary>Blob made of details and content.</summary>
    public BlobEnvelope(Func<TDetails> details, IContent content) : this(details, content.Stream, content.WriteTo) { }

    /// <summary>Blob that behaves like the given one.</summary>
    public BlobEnvelope(IBlob<TDetails> inner) : this(inner.Details, inner.Stream, inner.WriteTo) { }

    public TDetails Details() => details();

    public Task<Stream> Stream() => stream();

    public Task WriteTo(IContents contents, Guid location) => writeTo(contents, location);
}
