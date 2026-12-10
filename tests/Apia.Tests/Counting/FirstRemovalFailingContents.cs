using Apia.Memory.Blobs;

namespace Apia.Tests.Counting;

/// <summary>The given contents, whose first removal fails.</summary>
public sealed class FirstRemovalFailingContents(IContents inner) : IContents
{
    private int removals;

    public Task Write(Guid location, Stream raw) => inner.Write(location, raw);

    public Task<Stream> Stream(Guid location) => inner.Stream(location);

    public Task Remove(IReadOnlyCollection<Guid> locations) =>
        Interlocked.Increment(ref removals) == 1
            ? throw new IOException("The contents are out of reach.")
            : inner.Remove(locations);
}
