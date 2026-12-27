using Apia.Memory.Store;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Storing;

public sealed class AsChangeStagingStoresTests
{
    [Fact]
    public void Store_IsMadeForEachChangeSet()
    {
        var changeSets = new List<string>();
        var stores = new AsChangeStagingStores<string, Post>(changeSet =>
        {
            changeSets.Add(changeSet);
            return new ReadOnlyStore<Post>();
        });
        stores.Store<Post>("first");
        stores.Store<Post>("second");

        Assert.Equal(["first", "second"], changeSets);
    }

    [Fact]
    public void Store_AnswersNone_ForAnotherEntity() =>
        Assert.True(
            new AsChangeStagingStores<string, Post>(_ => new ReadOnlyStore<Post>())
                .Store<User>("changes")
                .Match(_ => false, none => true)
        );
}
