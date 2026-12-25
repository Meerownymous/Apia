namespace Apia.Memory.Branch;

/// <summary>Memorizing that gives the same branch every time.</summary>
public sealed class AsMemorizing(IBranch branch) : MemorizingEnvelope(() => branch);
