using Apia.Memory.Blobs;

namespace Apia.Tests.Counting;

/// <summary>Contents that note each location written or removed.</summary>
public sealed class RWChangeNotingContents(IContents inner, ICollection<Guid> written, ICollection<Guid> removed)
    : ContentsEnvelope(
        (location, raw) =>
        {
            lock (written)
                written.Add(location);
            return inner.Write(location, raw);
        },
        inner.Stream,
        (location, size) =>
            new LocationNotingUpload(
                inner.Upload(location, size),
                location,
                written
            ),
        locations =>
        {
            lock (removed)
                foreach (var location in locations)
                    removed.Add(location);
            return inner.Remove(locations);
        }
    );
