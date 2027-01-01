namespace Apia.Memory.Blobs;

/// <summary>Blob made of functions.</summary>
public abstract class BlobEnvelope<TDetails>(
    Func<TDetails> details, Func<Task<Stream>> rawData, Func<IContents, Guid, Task> writeTo
)
    : IBlob<TDetails>
{
    /// <summary>Blob that writes its stream to the contents.</summary>
    public BlobEnvelope(Func<TDetails> details, Func<Task<Stream>> rawData) : this(details, new LambdaContent(rawData)) { }

    /// <summary>Blob made of details and content.</summary>
    public BlobEnvelope(Func<TDetails> details, IContent content) : this(details, content.RawData, content.WriteTo) { }

    /// <summary>Blob that behaves like the given one.</summary>
    public BlobEnvelope(IBlob<TDetails> inner) : this(inner.Details, inner.RawData, inner.WriteTo) { }

    public TDetails Details() => details();

    public Task<Stream> RawData() => rawData();

    public Task WriteTo(IContents contents, Guid location) => writeTo(contents, location);
}
