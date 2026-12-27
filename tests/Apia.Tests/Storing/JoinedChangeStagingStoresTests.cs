using Apia.Memory.Store;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Storing;

public sealed class JoinedChangeStagingStoresTests
{
    [Fact]
    public void Store_OfAnEntityGivenBefore_IsMadeForEachChangeSet()
    {
        var changeSets = new List<string>();
        var stores = new JoinedChangeStagingStores<string>(
            new AsChangeStagingStores<string, User>(changeSet =>
            {
                changeSets.Add(changeSet);
                return new ReadOnlyStore<User>();
            }),
            new AsChangeStagingStores<string, Post>(_ => new ReadOnlyStore<Post>())
        );
        stores.Store<User>("first");
        stores.Store<User>("second");

        Assert.Equal(["first", "second"], changeSets);
    }

    [Fact]
    public void Store_IsMadeByTheLastPart_OfTwoForOneEntity()
    {
        var askedParts = new List<string>();
        new JoinedChangeStagingStores<string>(
            new AsChangeStagingStores<string, Post>(_ =>
            {
                askedParts.Add("first");
                return new ReadOnlyStore<Post>();
            }),
            new AsChangeStagingStores<string, Post>(_ =>
            {
                askedParts.Add("last");
                return new ReadOnlyStore<Post>();
            })
        ).Store<Post>("changes");

        Assert.Equal(["last"], askedParts);
    }

    [Fact]
    public void Store_AnswersNone_ForAnEntityOfNoPart() =>
        Assert.True(
            new JoinedChangeStagingStores<string>(
                new AsChangeStagingStores<string, User>(_ => new ReadOnlyStore<User>()),
                new AsChangeStagingStores<string, Post>(_ => new ReadOnlyStore<Post>())
            ).Store<Comment>("changes")
                .Match(_ => false, none => true)
        );
}
