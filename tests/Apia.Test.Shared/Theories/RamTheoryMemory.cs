using Apia.Memory;
using Apia.Query;
using Apia.Ram;

namespace Apia.Test.Shared.Theories;

/// <summary>A theory memory in the process, each memory of it empty, answering queries through the given warps.</summary>
public sealed class RamTheoryMemory(IWarps warps)
    : TheoryMemoryEnvelope(blueprints =>
        new DeterminismVerifyingMemory(
            new RamMemory(warps, blueprints)
        )
    )
{
    /// <summary>A theory memory whose memories answer every query by its own implementation.</summary>
    public RamTheoryMemory() : this(new EmptyWarps()) { }
}
