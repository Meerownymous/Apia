namespace Apia.Memory.Blobs;

/// <summary>A blob that answers as the one given.</summary>
public abstract class BlobEnvelope<TDetails>(IBlob<TDetails> inner) : IBlob<TDetails>
{
    public TDetails Details() => inner.Details();

    public Task<Stream> Stream() => inner.Stream();
}
