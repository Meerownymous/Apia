using Xunit;

namespace Apia.Test.Shared.Theories;

/// <summary>The theory memories that save an entity a hand-written identity names: Ram and File.</summary>
public sealed class HandWrittenIdentityTheoryMemoryBundle : TheoryData<ITheoryMemory>
{
    /// <summary>The theory memories whose memories answer every query by its own implementation.</summary>
    public HandWrittenIdentityTheoryMemoryBundle()
    {
        foreach (var memory in
            ((IEnumerable<ITheoryMemory>)new TheoryMemoryBundle())
                .Where(memory => memory is RamTheoryMemory or FileTheoryMemory)
        )
            Add(memory);
    }
}
