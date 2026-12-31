namespace Apia.Memory.Blobs;

/// <summary>Contents that only note a removal and leave the raw data in place.</summary>
// Each written location is noted too.
public sealed class LocationNotingContents(IContents inner, ICollection<Guid> writtenLocations, ICollection<Guid> removedLocations)
    : ContentsEnvelope(
        (location, raw) =>
        {
            lock (writtenLocations)
                writtenLocations.Add(location);
            return inner.Write(location, raw);
        },
        inner.Stream,
        (location, size) =>
            new LocationNotingUpload(
                inner.Upload(location, size),
                location,
                writtenLocations
            ),
        locations =>
        {
            lock (removedLocations)
                foreach (var location in locations)
                    removedLocations.Add(location);
            return Task.CompletedTask;
        }
    );
