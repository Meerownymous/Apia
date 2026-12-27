namespace Apia.Memory.Branch;

/// <summary>New branch of a memory.</summary>
public sealed class NewBranch(IMemory memory)
    : BranchEnvelope(() =>
        memory.Memorizing()
            .NewBranch()
    );
