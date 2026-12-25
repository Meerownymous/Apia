using Apia.Memory.Blueprint;
using Apia.Memory;

namespace Apia.Test.Shared.Theories;

/// <summary>A method that makes a memory from a blueprint: <c>blueprint.In(theoryMemory)</c>.</summary>
public static class TheoryMemorySmarts
{
    /// <summary>A new memory of the blueprint in this theory memory.</summary>
    public static IMemory In(this IBlueprint blueprint, ITheoryMemory memory) => memory.Memory(blueprint);
}
