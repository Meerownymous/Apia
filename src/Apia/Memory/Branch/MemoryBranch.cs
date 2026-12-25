namespace Apia.Memory.Branch;

/// <summary>New branch of a memory.</summary>
public sealed class MemoryBranch(IMemory memory)
    : BranchEnvelope(() =>
        memory.Memorizing()
            .NewBranch()
    );
