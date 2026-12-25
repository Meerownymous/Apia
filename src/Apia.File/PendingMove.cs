namespace Apia.File;

/// <summary>A written file that still has to be moved to its target.</summary>
public sealed record PendingMove(string Pending, string Target);
