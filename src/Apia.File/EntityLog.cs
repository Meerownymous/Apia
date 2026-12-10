using System.Collections.Immutable;
using OneOf;

namespace Apia.File;

/// <summary>
/// What the commit log holds of one entity, known by its directory and name: where each changed id now lies in the
/// log, or that it was removed, and the sequence of the last commit that changed the entity.
/// </summary>
public sealed record EntityLog(
    string Directory,
    string Name,
    long Sequence,
    ImmutableDictionary<Guid, OneOf<StoredPlace, None>> Entries
);
