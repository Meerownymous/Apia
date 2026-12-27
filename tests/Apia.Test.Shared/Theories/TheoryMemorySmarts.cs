using Apia.Memory.Blueprint;
using Apia.Memory;

namespace Apia.Test.Shared.Theories;

/// <summary>Method that makes a memory from a blueprint: <c>blueprint.In(theoryMemory)</c>.</summary>
public static class TheoryMemorySmarts
{
    /// <summary>New memory of the blueprint in this theory memory.</summary>
    public static IMemory In(this IBlueprint blueprint, ITheoryMemory backend) =>
        new InBackendMemory(blueprint, backend);
}
