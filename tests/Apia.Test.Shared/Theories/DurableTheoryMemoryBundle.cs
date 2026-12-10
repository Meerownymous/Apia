using Xunit;

namespace Apia.Test.Shared.Theories;

/// <summary>The theory memories that outlive their process: File, and Postgres where APIA_POSTGRES_CONNECTION names a database.</summary>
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
