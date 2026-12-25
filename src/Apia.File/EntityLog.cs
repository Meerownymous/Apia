using System.Collections.Immutable;
using OneOf;

namespace Apia.File;

/// <summary>Place or removal of each changed id of one kind of entity, as the commit log has it.</summary>
public sealed record EntityLog(
    string Directory,
    string Name,
    long Sequence,
    ImmutableDictionary<Guid, OneOf<StoredPlace, None>> Entries
);
