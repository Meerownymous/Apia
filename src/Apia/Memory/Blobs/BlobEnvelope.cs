namespace Apia.Memory.Blobs;

/// <summary>A blob that takes its details and its raw data from the given functions.</summary>
public abstract class BlobEnvelope<TDetails>(Func<TDetails> details, Func<Task<Stream>> stream) : IBlob<TDetails>
{
    /// <summary>The blob that behaves as the given one.</summary>
    public BlobEnvelope(IBlob<TDetails> inner) : this(inner.Details, inner.Stream) { }

    public TDetails Details() => details();

    public Task<Stream> Stream() => stream();
}
