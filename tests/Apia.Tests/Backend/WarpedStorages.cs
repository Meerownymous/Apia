using Apia.Composition;
using Apia.Memory;
using Apia.Query;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Backend;

/// <summary>Every storage carrying a warp that counts seven posts whatever is stored.</summary>
public sealed class WarpedStorages : TheoryData<IStorage>
{
    public WarpedStorages()
    {
        foreach (var storage in
            (IEnumerable<IStorage>)new Storages(
                new EmptyWarps()
                    .With(
                        new HandWrittenPostCount(7)
                    )
            )
        )
            Add(storage);
    }
}
