namespace Apia.Memory.Blobs;

/// <summary>A blob whose details and raw data the given functions give.</summary>
public abstract class BlobEnvelope<TDetails>(Func<TDetails> details, Func<Task<Stream>> stream) : IBlob<TDetails>
{
    /// <summary>The blob that answers as the one given.</summary>
    public BlobEnvelope(IBlob<TDetails> inner) : this(inner.Details, inner.Stream) { }

    public TDetails Details() => details();

    public Task<Stream> Stream() => stream();
}
