namespace Apia.Blobs;

/// <summary>Contents that keep raw data as the ones given.</summary>
public abstract class ContentsEnvelope(IContents inner) : IContents
{
    public Task Write(Guid location, Stream raw) => inner.Write(location, raw);

    public Task<Stream> Content(Guid location) => inner.Content(location);

    public Task Remove(IReadOnlyCollection<Guid> locations) => inner.Remove(locations);
}
