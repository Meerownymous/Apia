using Apia.Memory;
using Apia.Memory.Blueprint;

namespace Apia.Test.Shared.Theories;

/// <summary>Memory of a blueprint in a theory memory.</summary>
public sealed class InBackendMemory(IBlueprint blueprint, ITheoryMemory backend)
    : MemoryEnvelope(() => backend.Memory(blueprint));

/// <summary>Method that makes a memory from a blueprint: <c>blueprint.In(theoryMemory)</c>.</summary>
public static partial class TheoryMemorySmarts
{
    /// <summary>New memory of the blueprint in this theory memory.</summary>
    public static IMemory In(this IBlueprint blueprint, ITheoryMemory backend) =>
        new InBackendMemory(blueprint, backend);
}
