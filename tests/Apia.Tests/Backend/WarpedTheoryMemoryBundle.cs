using Apia.Query;
using Apia.Test.Shared.Theories;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Backend;

/// <summary>The theory memories of every backend, with a warp that always counts seven posts.</summary>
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
