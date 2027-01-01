namespace Apia.Memory.Blobs;

/// <summary>Contents that only note a removal and leave the raw data in place.</summary>
// If a write breaks off, what it left is removed at once.
public sealed class LocationNotingContents(IContents inner, ICollection<Guid> removedLocations)
    : ContentsEnvelope(
        async (location, raw) =>
        {
            try
            {
                await inner.Write(location, raw);
            }
            catch
            {
                await inner.Remove([location]);
                throw;
            }
        },
        inner.RawData,
        locations =>
        {
            lock (removedLocations)
                foreach (var location in locations)
                    removedLocations.Add(location);
            return Task.CompletedTask;
        }
    );
