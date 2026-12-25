using Apia.Memory;
using Apia.Memory.Branch;

namespace Apia.Tests.Backend;

/// <summary>Memory whose writes all go through one branch.</summary>
// Its recall does not see the staged changes.
public sealed class BranchMemory(IMemory memory)
    : MemoryEnvelope(() =>
        new AsMemory(
            memory.Recall(),
            new AsMemorizing(memory.NewBranch())
        )
    );
