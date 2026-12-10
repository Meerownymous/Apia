using Apia.Memory.Blobs;

namespace Apia.Tests.Counting;

/// <summary>The given contents, noting each location written and each removed.</summary>
public sealed class WriteAndRemovalNotingContents(IContents inner, ICollection<Guid> written, ICollection<Guid> removed) : IContents
{
    public async Task Write(Guid location, Stream raw)
    {
        lock (written)
            written.Add(location);
        await inner.Write(location, raw);
    }

    public Task<Stream> Stream(Guid location) => inner.Stream(location);

    public async Task Remove(IReadOnlyCollection<Guid> locations)
    {
        lock (removed)
            foreach (var location in locations)
                removed.Add(location);
        await inner.Remove(locations);
    }
}
