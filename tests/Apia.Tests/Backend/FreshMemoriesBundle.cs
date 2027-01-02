using Xunit;

namespace Apia.Tests.Backend;

/// <summary>Fresh memories of every backend.</summary>
// Some refuse a condition outside the condition language, and others filter by it.
public sealed class FreshMemoriesBundle : TheoryData<IMemories>
{
    public FreshMemoriesBundle()
    {
        foreach (var memories in
            new ConditionVerifyingMemoriesBundle()
                .Concat<IMemories>(new UnwarpedFilteringMemoriesBundle())
        )
            Add(memories);
    }
}
