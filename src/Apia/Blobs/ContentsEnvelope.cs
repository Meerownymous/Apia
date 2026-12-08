namespace Apia.Blobs;

/// <summary>Contents that keep raw data as the ones given.</summary>
public abstract class ContentsEnvelope : IContents
{
    private readonly IContents inner;

    /// <summary>The contents that keep raw data as the ones given.</summary>
    public ContentsEnvelope(IContents inner) => this.inner = inner;

    public Task Write(Guid location, Stream raw) => inner.Write(location, raw);

    public Task<Stream> Content(Guid location) => inner.Content(location);

    public Task Remove(IReadOnlyCollection<Guid> locations) => inner.Remove(locations);
}
