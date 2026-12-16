using Xunit;

namespace Apia.Test.Shared.Theories;

/// <summary>The theory memories that keep an entity whose identity names no member: Ram and File.</summary>
public sealed class MemberlessIdentityMemoryBundle : TheoryData<ITheoryMemory>
{
    /// <summary>The theory memories of Ram and File.</summary>
    public MemberlessIdentityMemoryBundle()
    {
        foreach (var memory in
            ((IEnumerable<ITheoryMemory>)new TheoryMemoryBundle())
                .Where(memory => memory is RamTheoryMemory or FileTheoryMemory)
        )
            Add(memory);
    }
}
