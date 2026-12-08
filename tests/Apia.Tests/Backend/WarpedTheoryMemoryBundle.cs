using Apia.Composition;
using Apia.Query;
using Apia.Test.Shared.Theories;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Backend;

/// <summary>A theory memory on every backend, carrying a warp that counts seven posts whatever is stored.</summary>
public sealed class WarpedTheoryMemoryBundle : TheoryData<ITheoryMemory>
{
    public WarpedTheoryMemoryBundle()
    {
        foreach (var memory in
            (IEnumerable<ITheoryMemory>)new TheoryMemoryBundle(
                new EmptyWarps()
                    .With(
                        new HandWrittenPostCount(7)
                    )
            )
        )
            Add(memory);
    }
}
