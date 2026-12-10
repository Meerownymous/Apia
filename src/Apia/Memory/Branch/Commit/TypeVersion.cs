namespace Apia.Memory.Branch.Commit;

/// <summary>
/// The version an entity type stands at in one of its records, stored as an entity. A commit that writes the type
/// writes a fresh version into one of them.
/// </summary>
public sealed record TypeVersion(Guid Id, Guid Type, Guid Version);
