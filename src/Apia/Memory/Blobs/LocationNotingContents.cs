namespace Apia.Memory.Blobs;

/// <summary>The given contents, noting the location of each write and each removal; a removal leaves the raw data in place.</summary>
public sealed class LocationNotingContents(IContents inner, ICollection<Guid> written, ICollection<Guid> unnamed) : IContents
{
    public Task Write(Guid location, Stream raw)
    {
        // Noted before the write, so a write that fails part-way is noted as well.
        lock (written)
            written.Add(location);
        return inner.Write(location, raw);
    }

    public Task<Stream> Stream(Guid location) => inner.Stream(location);

    public Task Remove(IReadOnlyCollection<Guid> locations)
    {
        lock (unnamed)
            foreach (var location in locations)
                unnamed.Add(location);
        return Task.CompletedTask;
    }
}
