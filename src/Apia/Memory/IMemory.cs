using Apia.Memory.Scope;
using Apia.Memory.Branch;

namespace Apia.Memory;

/// <summary>Entities kept, read through a recall and changed through branches.</summary>
public interface IMemory
{
    /// <summary>What this memory holds.</summary>
    IRecall Recall();

    /// <summary>The side that changes what this memory holds.</summary>
    IMemorizing Memorizing();

    /// <summary>This memory within the given scopes, its warps answering within them too.</summary>
    IMemory Scoped(IScopes scopes);
}
