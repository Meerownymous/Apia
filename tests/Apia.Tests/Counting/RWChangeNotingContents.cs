using Apia.Memory.Blobs;

namespace Apia.Tests.Counting;

/// <summary>The given contents, which note each location that is written or removed.</summary>
public sealed class RWChangeNotingContents(IContents inner, ICollection<Guid> written, ICollection<Guid> removed)
    : ContentsEnvelope(
        (location, raw) =>
        {
            lock (written)
                written.Add(location);
            return inner.Write(location, raw);
        },
        inner.Stream,
        locations =>
        {
            lock (removed)
                foreach (var location in locations)
                    removed.Add(location);
            return inner.Remove(locations);
        }
    );
