namespace Apia.Memory.Branch.Commit;

/// <summary>
/// That a write went through, for the places that run work under a turn and have nothing of their own
/// to report back from it.
/// </summary>
public readonly record struct Written;
