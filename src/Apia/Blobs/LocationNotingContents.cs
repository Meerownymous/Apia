namespace Apia.Blobs;

/// <summary>
/// The given contents as one branch uses them: raw data is written at once, its location noted as written; raw data
/// removed stays until the commit, its location noted as unnamed.
/// </summary>
public sealed class LocationNotingContents(IContents inner, ICollection<Guid> written, ICollection<Guid> unnamed) : IContents
{
    public Task Write(Guid location, Stream raw)
    {
        // Noted before the write, so a write that fails part-way is removed with the rest.
        lock (written)
            written.Add(location);
        return inner.Write(location, raw);
    }

    public Task<Stream> Content(Guid location) => inner.Content(location);

    public Task Remove(IReadOnlyCollection<Guid> locations)
    {
        lock (unnamed)
            foreach (var location in locations)
                unnamed.Add(location);
        return Task.CompletedTask;
    }
}
