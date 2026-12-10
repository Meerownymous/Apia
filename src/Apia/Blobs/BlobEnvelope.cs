namespace Apia.Blobs;

/// <summary>A blob that answers as the one given.</summary>
public abstract class BlobEnvelope<TDetails> : IBlob<TDetails>
{
    private readonly IBlob<TDetails> inner;

    /// <summary>The blob that answers as the one given.</summary>
    public BlobEnvelope(IBlob<TDetails> inner) => this.inner = inner;

    public Guid Id() => inner.Id();

    public TDetails Details() => inner.Details();

    public Task<Stream> Stream() => inner.Stream();
}
