using Apia.Memory;
using Apia.Query;
using Apia.Ram;

namespace Apia.Test.Shared.Theories;

/// <summary>Theory memory in this process, whose memories always start empty.</summary>
public sealed class RamTheoryMemory(IWarps warps)
    : TheoryMemoryEnvelope(blueprints =>
        new DeterminismVerifyingMemory(
            new RamMemory(warps, blueprints)
        )
    )
{
    /// <summary>Theory memory without warps.</summary>
    public RamTheoryMemory() : this(new EmptyWarps()) { }
}
