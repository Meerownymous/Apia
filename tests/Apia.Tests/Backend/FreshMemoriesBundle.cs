using Xunit;

namespace Apia.Tests.Backend;

/// <summary>Fresh memories over every backend, those that refuse a condition outside the language and those that filter it.</summary>
public sealed class FreshMemoriesBundle : TheoryData<IFreshMemories>
{
    public FreshMemoriesBundle()
    {
        foreach (var memories in (IEnumerable<IFreshMemories>)new ConditionVerifyingMemoriesBundle())
            Add(memories);
        foreach (var memories in (IEnumerable<IFreshMemories>)new UnwarpedFilteringMemoriesBundle())
            Add(memories);
    }
}
