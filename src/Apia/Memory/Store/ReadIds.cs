namespace Apia.Memory.Store;

/// <summary>Every id the given reads name, found or absent, each once.</summary>
public sealed class ReadIds(Reads reads) : ReadOnlyCollectionEnvelope<Guid>(() =>
    new HashSet<Guid>(
        reads.Found.Keys.Concat(reads.Absent)
    )
);
