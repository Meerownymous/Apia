using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Warp;

public sealed class WarpsOfAggregateTests
{
    [Fact]
    public void Results_AreNone_ForAnotherAggregate() =>
        Assert.True(
            new BlankUserFeedWarp()
                .AsWarps()
                .Results(
                    new AllPostsQuery(),
                    new DeterminismVerifyingMemory(new RamMemory(new ExampleBlueprint()))
                        .Recall(),
                    new EmptyScopes()
                ).Match(_ => false, none => true)
        );

    [Fact]
    public async Task Results_LeaveOutWhatTheHandedScopesExclude() =>
        Assert.Empty(
            await new GivenAllPostsWarp(
                new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
            ).AsWarps()
                .Results(
                    new AllPostsQuery(),
                    new DeterminismVerifyingMemory(new RamMemory(new ExampleBlueprint()))
                        .Recall(),
                    new OwnerScopes<Post>(post => post.AuthorId, Guid.NewGuid())
                ).Match(results => results, _ => AsyncEnumerable.Empty<Post>())
                .ToListAsync()
        );

    [Fact]
    public void Result_IsNone_ForAnAggregateWarp() =>
        Assert.True(
            new BlankUserFeedWarp()
                .AsWarps()
                .Result(
                    new PostCountQuery(Guid.NewGuid()),
                    new DeterminismVerifyingMemory(new RamMemory(new ExampleBlueprint()))
                        .Recall(),
                    new EmptyScopes()
                ).Match(_ => false, none => true)
        );
}
