using Apia.Blobs;

namespace Apia.Tests.Counting;

/// <summary>The given contents, noting each location raw data is written under and each location removed.</summary>
public sealed class RecordedContents(IContents inner, ICollection<Guid> written, ICollection<Guid> removed) : IContents
{
    public async Task Write(Guid location, Stream raw)
    {
        lock (written)
            written.Add(location);
        await inner.Write(location, raw);
    }

    public Task<Stream> Content(Guid location) => inner.Content(location);

    public async Task Remove(IReadOnlyCollection<Guid> locations)
    {
        lock (removed)
            foreach (var location in locations)
                removed.Add(location);
        await inner.Remove(locations);
    }
}
