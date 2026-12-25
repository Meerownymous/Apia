using Apia.Memory.Store;

namespace Apia.Memory.Branch.Revisions;

/// <summary>The ids of revisions, the same for every kind of entity.</summary>
public sealed class RevisionIds() : ReadOnlyCollectionEnvelope<Guid>(() => NumberedIds(REVISION_COUNT))
{
    // Every memory on the same database has to use the same number.
    private const int REVISION_COUNT = 64;

    /// <summary>The given number of ids.</summary>
    private static IReadOnlyCollection<Guid> NumberedIds(int count) =>
        Enumerable
            .Range(0, count)
            .Select(number => new Guid(number, 0x7265, 0x7669, (byte)'r', (byte)'e', (byte)'v', (byte)'i', (byte)'s', (byte)'i', (byte)'o', (byte)'n'))
            .ToArray();
}
