namespace Apia.Memory.Branch;

/// <summary>A new branch of the given memory.</summary>
public sealed class MemoryBranch(IMemory memory)
    : BranchEnvelope(() =>
        memory.Memorizing()
            .NewBranch()
    );
