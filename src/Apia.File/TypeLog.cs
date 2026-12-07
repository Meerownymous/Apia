using System.Collections.Immutable;
using OneOf;
using Apia;

namespace Apia.File;

/// <summary>
/// What the commit log holds for one entity type, known by its directory and name: where each changed id now
/// lies in the log, or that it was removed, and the generation of the last commit that changed the type.
/// </summary>
public sealed record TypeLog(
    string Directory,
    string Type,
    long Generation,
    ImmutableDictionary<Guid, OneOf<StoredPlace, None>> Entries
);
