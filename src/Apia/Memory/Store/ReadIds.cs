namespace Apia.Memory.Store;

/// <summary>Ids that were read, whether found or not, each listed once.</summary>
public sealed class ReadIds(Reads reads) : ReadOnlyCollectionEnvelope<Guid>(() =>
    new HashSet<Guid>(
        reads.Found.Keys.Concat(reads.Absent)
    )
);
