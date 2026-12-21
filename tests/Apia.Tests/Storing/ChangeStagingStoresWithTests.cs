using Apia.Memory.Store;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Storing;

/// <summary>The given change staging stores with the store of one more entity.</summary>
public sealed class ChangeStagingStoresWithTests
{
    [Fact]
    public void New_TakesTheBytesOfItsOwnFieldsAlone()
    {
        var inner = new EmptyChangeStagingStores<Guid>();
        Func<Guid, IStore<Post>> changeSetAsStore = static _ => throw new InvalidOperationException("No store is asked.");
        // Made once before, so that what the first construction loads is not counted.
        new ChangeStagingStoresWith<Guid, Post>(inner, changeSetAsStore);
        var before = GC.GetAllocatedBytesForCurrentThread();
        new ChangeStagingStoresWith<Guid, Post>(inner, changeSetAsStore);

        // Postgres makes one for each entity of every commit: a header of 16 bytes and its two references.
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 32);
    }
}
