namespace Apia.Memory.Branch.Commit;

/// <summary>A question a branch asked whose answer still holds, named by its query as the query prints.</summary>
public readonly record struct Held(string Query);
