using System.Collections.Immutable;
using OneOf;

namespace Apia.File;

/// <summary>
/// What the commit log has about one kind of entity: the place of each changed id, or that it was removed.
/// </summary>
public sealed record EntityLog(
    string Directory,
    string Name,
    long Sequence,
    ImmutableDictionary<Guid, OneOf<StoredPlace, None>> Entries
);
