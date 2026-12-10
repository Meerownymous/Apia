using Apia.Memory.Store;

namespace Apia.Memory.Branch.Revisions;

/// <summary>The ids that the revisions of one entity type have, the same for every type.</summary>
public sealed class RevisionIds() : ReadOnlyCollectionEnvelope<Guid>(() => ALL)
{
    // Every memory over one database has to use the same number.
    private const int REVISIONS_PER_TYPE = 64;

    private static readonly IReadOnlyCollection<Guid> ALL = Numbered(REVISIONS_PER_TYPE);

    /// <summary>As many ids as given.</summary>
    private static IReadOnlyCollection<Guid> Numbered(int count) =>
        Enumerable
            .Range(0, count)
            .Select(number => new Guid(number, 0x7265, 0x7669, "revision"u8.ToArray()))
            .ToHashSet();
}
