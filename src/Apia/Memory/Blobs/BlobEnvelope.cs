namespace Apia.Memory.Blobs;

/// <summary>Blob made of functions.</summary>
public abstract class BlobEnvelope<TDetails>(Func<TDetails> details, Func<Task<Stream>> stream) : IBlob<TDetails>
{
    /// <summary>Blob that behaves like the given one.</summary>
    public BlobEnvelope(IBlob<TDetails> inner) : this(inner.Details, inner.Stream) { }

    public TDetails Details() => details();

    public Task<Stream> Stream() => stream();
}
