namespace Apia.File;

/// <summary>A file written beside the one it is to replace, and the file it replaces.</summary>
public sealed record PendingMove(string Pending, string Target);
