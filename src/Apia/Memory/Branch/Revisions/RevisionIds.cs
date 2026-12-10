using Apia.Memory.Store;

namespace Apia.Memory.Branch.Revisions;

/// <summary>The ids that revisions have, the same for every entity.</summary>
public sealed class RevisionIds() : ReadOnlyCollectionEnvelope<Guid>(() => NumberedIds(REVISION_COUNT))
{
    // Every memory over one database has to use the same number.
    private const int REVISION_COUNT = 64;

    /// <summary>As many ids as given.</summary>
    private static IReadOnlyCollection<Guid> NumberedIds(int count) =>
        Enumerable
            .Range(0, count)
            .Select(number => new Guid(number, 0x7265, 0x7669, (byte)'r', (byte)'e', (byte)'v', (byte)'i', (byte)'s', (byte)'i', (byte)'o', (byte)'n'))
            .ToArray();
}
