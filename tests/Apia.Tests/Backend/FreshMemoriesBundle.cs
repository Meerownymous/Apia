using Xunit;

namespace Apia.Tests.Backend;

/// <summary>Fresh memories of every backend.</summary>
// Some refuse a condition outside the condition language, and the others filter by it.
public sealed class FreshMemoriesBundle : TheoryData<IFreshMemories>
{
    public FreshMemoriesBundle()
    {
        foreach (var memories in
            new ConditionVerifyingMemoriesBundle()
                .Concat<IFreshMemories>(new UnwarpedFilteringMemoriesBundle())
        )
            Add(memories);
    }
}
