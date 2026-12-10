using Apia.Identity;
using Apia.Memory;

namespace Apia.Test.Shared.Theories;

/// <summary>Fluent composition of a memory in a theory memory: <c>identities.In(theoryMemory)</c>.</summary>
public static class TheoryMemorySmarts
{
    /// <summary>A memory of these identities, built in the given theory memory.</summary>
    public static IMemory In(this IIdentities identities, ITheoryMemory memory) => memory.Memory(identities);
}
