namespace Apia.Memory.Branch.Commit;

/// <summary>
/// The latest commit that wrote one entity type through one of the records the type's commits are spread across,
/// stored as an entity; a commit writes one for every type it writes, so a branch tells from these whether a type was
/// written since it asked.
/// </summary>
public sealed record TypeCommit(Guid Id, Guid Type, Guid Commit);
