using Apia.Memory.Store;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Storing;

/// <summary>Tests of change staging stores to which the store of one more entity is added.</summary>
public sealed class ChangeStagingStoresWithTests
{
    [Fact]
    public void Store_IsMadeForEachChangeSet()
    {
        var changeSets = new List<string>();
        var stores = new EmptyChangeStagingStores<string>()
            .With<string, Post>(changeSet =>
            {
                changeSets.Add(changeSet);
                return new ReadOnlyStore<Post>();
            });
        stores.Store<Post>("first");
        stores.Store<Post>("second");

        Assert.Equal(["first", "second"], changeSets);
    }

    [Fact]
    public void Store_OfAnEntityGivenBefore_IsMadeForEachChangeSet()
    {
        var changeSets = new List<string>();
        var stores = new EmptyChangeStagingStores<string>()
            .With<string, User>(changeSet =>
            {
                changeSets.Add(changeSet);
                return new ReadOnlyStore<User>();
            }).With<string, Post>(_ => new ReadOnlyStore<Post>());
        stores.Store<User>("first");
        stores.Store<User>("second");

        Assert.Equal(["first", "second"], changeSets);
    }

    [Fact]
    public void Store_AnswersNone_ForAnotherEntity() =>
        Assert.True(
            new EmptyChangeStagingStores<string>()
                .With<string, Post>(_ => new ReadOnlyStore<Post>())
                .Store<User>("changes")
                .Match(_ => false, none => true)
        );
}
