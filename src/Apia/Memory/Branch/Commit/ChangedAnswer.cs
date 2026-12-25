namespace Apia.Memory.Branch.Commit;

/// <summary>A question whose answer changed, named by the text of its query.</summary>
public sealed record ChangedAnswer(string Query);
