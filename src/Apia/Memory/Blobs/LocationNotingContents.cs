namespace Apia.Memory.Blobs;

/// <summary>
/// The given contents, noting the location of each write and each removal; a removal leaves the raw data in place.
/// </summary>
public sealed class LocationNotingContents(IContents inner, ICollection<Guid> writtenLocations, ICollection<Guid> removedLocations)
    : ContentsEnvelope(
        (location, raw) =>
        {
            // Noted before the write, so a write that fails part-way is noted as well.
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
