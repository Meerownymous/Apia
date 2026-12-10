namespace Apia.Memory.Blobs;

/// <summary>Contents that keep raw data as the ones given.</summary>
public abstract class ContentsEnvelope(IContents inner) : IContents
{
    public Task Write(Guid location, Stream raw) => inner.Write(location, raw);

    public Task<Stream> Stream(Guid location) => inner.Stream(location);

    public Task Remove(IReadOnlyCollection<Guid> locations) => inner.Remove(locations);
}
