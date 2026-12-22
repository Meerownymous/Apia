using Apia.Query;
using Apia.Test.Shared.Theories;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Backend;

/// <summary>A theory memory on every backend, with a warp that counts seven posts whatever is stored.</summary>
public sealed class WarpedTheoryMemoryBundle : TheoryData<ITheoryMemory>
{
    public WarpedTheoryMemoryBundle()
    {
        foreach (var memory in
            new TheoryMemoryBundle(
                new EmptyWarps()
                    .With(
                        new GivenPostCountWarp(7)
                    )
            ).AsEnumerable<ITheoryMemory>()
        )
            Add(memory);
    }
}
