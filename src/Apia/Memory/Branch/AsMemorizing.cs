namespace Apia.Memory.Branch;

/// <summary>A memorizing that gives the same branch every time.</summary>
public sealed class AsMemorizing(IBranch branch) : MemorizingEnvelope(() => branch);
