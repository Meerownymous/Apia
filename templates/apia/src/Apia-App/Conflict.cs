namespace Apia_App;

/// <summary>Outcome: the data changed in the meantime.</summary>
public sealed record Conflict(string Reason);
