using Apia.Memory.Blueprints;
using Apia.Memory;

namespace Apia.Test.Shared.Theories;

/// <summary>Fluent composition of a memory in a theory memory: <c>blueprint.In(theoryMemory)</c>.</summary>
public static class TheoryMemorySmarts
{
    /// <summary>A memory of the blueprint, built in the given theory memory.</summary>
    public static IMemory In(this IBlueprint blueprint, ITheoryMemory memory) => memory.Memory(blueprint);
}
