using Apia.Memory;
using Apia.Memory.Branch;

namespace Apia;

/// <summary>Fluent access to a branch: <c>memory.NewBranch()</c>.</summary>
public static class BranchSmarts
{
    /// <summary>A new branch of this memory.</summary>
    public static IBranch NewBranch(this IMemory memory) => new MemoryBranch(memory);
}
