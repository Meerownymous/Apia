namespace Apia.File;

/// <summary>File that is already written but still has to be moved to its target.</summary>
public sealed record PendingMove(string Pending, string Target);
