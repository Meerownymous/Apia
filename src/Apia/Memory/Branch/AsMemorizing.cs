namespace Apia.Memory.Branch;

/// <summary>The given branch as a memorizing, whose every new branch is that branch.</summary>
public sealed class AsMemorizing(IBranch branch) : MemorizingEnvelope(() => branch);
