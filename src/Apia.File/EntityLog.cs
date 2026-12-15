using System.Collections.Immutable;
using OneOf;

namespace Apia.File;

/// <summary>What the commit log holds of one entity: where each changed id lies, or that it was removed.</summary>
public sealed record EntityLog(
    string Directory,
    string Name,
    long Sequence,
    ImmutableDictionary<Guid, OneOf<StoredPlace, None>> Entries
);
