using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Entities;

namespace Apia;

/// <summary>Fluent access to the entities of a branch or a memory: <c>branch.Entities&lt;Post&gt;()</c>.</summary>
public static class EntitySmarts
{
    /// <summary>The entities that this branch reads.</summary>
    public static IEntities<T> Entities<T>(this IBranch branch) => new BranchEntities<T>(branch);

    /// <summary>The entities that this memory reads.</summary>
    public static IEntities<T> Entities<T>(this IMemory memory) => new MemoryEntities<T>(memory);
}
