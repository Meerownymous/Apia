using System.Collections.Immutable;
using OneOf;

namespace Apia.File;

/// <summary>Changed ids of one kind of entity in the commit log, each with its new place or its removal.</summary>
public sealed record EntityLog(
    string Directory,
    string Name,
    long Sequence,
    ImmutableDictionary<Guid, OneOf<StoredPlace, None>> Entries
);
