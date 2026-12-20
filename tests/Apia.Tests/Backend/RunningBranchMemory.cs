using Apia.Memory;
using Apia.Memory.Branch;

namespace Apia.Tests.Backend;

/// <summary>A memory built from a running branch of the given memory, which recalls through that memory.</summary>
public sealed class RunningBranchMemory(IMemory memory)
    : MemoryEnvelope(() =>
        new AsMemory(
            memory.Recall(),
            new AsMemorizing(memory.NewBranch())
        )
    );
