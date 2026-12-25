namespace Apia.Memory.Store;

/// <summary>Every id that was read, found or not, each named once.</summary>
public sealed class ReadIds(Reads reads) : ReadOnlyCollectionEnvelope<Guid>(() =>
    new HashSet<Guid>(
        reads.Found.Keys.Concat(reads.Absent)
    )
);
