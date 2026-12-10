namespace Apia.Memory.Branch.Commit;

/// <summary>A question whose answer still holds, named by its query as the query prints.</summary>
public readonly record struct Held(string Query);
