namespace Apia.Memory.Blobs;

/// <summary>The given contents, which only note a removal and leave the raw data in place.</summary>
// They note each written location too.
public sealed class LocationNotingContents(IContents inner, ICollection<Guid> writtenLocations, ICollection<Guid> removedLocations)
    : ContentsEnvelope(
        (location, raw) =>
        {
            // Noted before the write, so a write that fails halfway is noted too.
            lock (writtenLocations)
                writtenLocations.Add(location);
            return inner.Write(location, raw);
        },
        inner.Stream,
        locations =>
        {
            lock (removedLocations)
                foreach (var location in locations)
                    removedLocations.Add(location);
            return Task.CompletedTask;
        }
    );
