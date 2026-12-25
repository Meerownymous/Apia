namespace Apia.File;

/// <summary>Written file that still has to be moved to its target.</summary>
public sealed record PendingMove(string Pending, string Target);
