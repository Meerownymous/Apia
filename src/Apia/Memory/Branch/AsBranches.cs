namespace Apia.Memory.Branch;

/// <summary>The given branch as branches, every one of them that branch.</summary>
public sealed class AsBranches(IBranch branch) : BranchesEnvelope(() => branch);
