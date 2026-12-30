using Apia.Memory;
using Apia.Memory.Branch;

namespace Apia.Tests.Backend;

/// <summary>Memory whose writes all go through one branch.</summary>
// The recall doesn't see the staged changes.
public sealed class BranchMemory(IMemory memory)
    : MemoryEnvelope(() =>
        new AsMemory(
            memory.Recall(),
            new AsMemorizing(memory.NewBranch())
        )
    );
