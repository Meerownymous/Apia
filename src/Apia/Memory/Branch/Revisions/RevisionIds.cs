using Apia.Memory.Store;

namespace Apia.Memory.Branch.Revisions;

/// <summary>The ids that revisions have, the same for every entity.</summary>
public sealed class RevisionIds() : ReadOnlyCollectionEnvelope<Guid>(() => ALL)
{
    // Every memory over one database has to use the same number.
    private const int REVISION_COUNT = 64;

    private static readonly IReadOnlyCollection<Guid> ALL = NumberedIds(REVISION_COUNT);

    /// <summary>As many ids as given.</summary>
    private static IReadOnlyCollection<Guid> NumberedIds(int count) =>
        Enumerable
            .Range(0, count)
            .Select(number => new Guid(number, 0x7265, 0x7669, "revision"u8.ToArray()))
            .ToHashSet();
}
