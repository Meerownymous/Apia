namespace Apia.Memory.Blobs;

/// <summary>Contents that ignore a failed removal.</summary>
public sealed class RemovalForgivingContents(IContents inner)
    : ContentsEnvelope(
        inner.Write,
        inner.RawData,
        async locations =>
        {
            try
            {
                if (locations.Count > 0)
                    await inner.Remove(locations);
            }
            catch (Exception)
            {
            }
        }
    );
