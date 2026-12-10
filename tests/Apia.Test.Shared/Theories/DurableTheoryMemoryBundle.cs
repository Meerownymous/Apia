using Xunit;

namespace Apia.Test.Shared.Theories;

/// <summary>A theory memory on every backend that outlives its process: File, and Postgres where one is named.</summary>
public sealed class DurableTheoryMemoryBundle : TheoryData<ITheoryMemory>
{
    /// <summary>The durable theory memories whose memories answer every query by its own implementation.</summary>
    public DurableTheoryMemoryBundle()
    {
        foreach (var memory in
            ((IEnumerable<ITheoryMemory>)new TheoryMemoryBundle())
                .Where(memory => memory is not RamTheoryMemory)
        )
            Add(memory);
    }
}
