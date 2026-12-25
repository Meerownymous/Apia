using Apia.Memory;
using Apia.Memory.Branch;

namespace Apia.Tests.Backend;

/// <summary>A memory whose writes go through one branch of the given memory.</summary>
// Its recall is that of the given memory itself.
public sealed class BranchMemory(IMemory memory)
    : MemoryEnvelope(() =>
        new AsMemory(
            memory.Recall(),
            new AsMemorizing(memory.NewBranch())
        )
    );
