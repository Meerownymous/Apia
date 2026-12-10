using Apia.Composition;
using Apia.Query;
using Apia.Ram;

namespace Apia.Test.Shared.Theories;

/// <summary>A theory memory in the process, each memory of it holding nothing yet.</summary>
public sealed class RamTheoryMemory(IWarps warps)
    : TheoryMemoryEnvelope(types =>
        new RamMemory(warps, types)
    )
{
    /// <summary>A theory memory whose memories answer every query by its own implementation.</summary>
    public RamTheoryMemory() : this(new EmptyWarps()) { }
}
