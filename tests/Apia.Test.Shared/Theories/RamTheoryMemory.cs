using Apia.Composition;
using Apia.Query;
using Apia.Ram;

namespace Apia.Test.Shared.Theories;

/// <summary>A theory memory in the process, each memory of it holding nothing yet.</summary>
public sealed class RamTheoryMemory : TheoryMemoryEnvelope
{
    /// <summary>A theory memory whose memories answer every query by its own implementation.</summary>
    public RamTheoryMemory()
        : base(identities =>
            new RamMemory(identities)
        )
    {
    }

    /// <summary>A theory memory whose memories answer through the given warps.</summary>
    public RamTheoryMemory(IWarps warps)
        : base(identities =>
            new RamMemory(
                new JoinedIdentities(identities),
                warps
            )
        )
    {
    }
}
