using Apia.Memory;
using Apia.Query;
using Apia.Ram;

namespace Apia.Test.Shared.Theories;

/// <summary>A theory memory in this process, whose memories always start empty.</summary>
public sealed class RamTheoryMemory(IWarps warps)
    : TheoryMemoryEnvelope(blueprints =>
        new DeterminismVerifyingMemory(
            new RamMemory(warps, blueprints)
        )
    )
{
    /// <summary>A theory memory without warps.</summary>
    public RamTheoryMemory() : this(new EmptyWarps()) { }
}
