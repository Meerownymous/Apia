using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Warp;

public sealed class JoinedWarpsTests
{
    [Fact]
    public async Task Result_IsTheAnswerOfTheProjectionWarpAmongThem() =>
        Assert.Equal(
            41,
            await new JoinedWarps(
                new GivenPostCountWarp(41)
                    .AsWarps(),
                new BlankUserFeedWarp()
                    .AsWarps()
            ).Result(
                new PostCountQuery(Guid.NewGuid()),
                new DeterminismVerifyingMemory(new RamMemory(new ExampleBlueprint()))
                    .Recall(),
                new EmptyScopes()
            ).Match(result => result, _ => Task.FromResult(-1))
        );

    [Fact]
    public async Task Results_AreTheAnswerOfTheAggregateWarpAmongThem() =>
        Assert.Equal(
            3,
            await new JoinedWarps(
                new BlankUserFeedWarp()
                    .AsWarps(),
                new GivenPostCountWarp(41)
                    .AsWarps()
            ).Results(
                new UserFeedQuery(Guid.NewGuid(), 3),
                new DeterminismVerifyingMemory(new RamMemory(new ExampleBlueprint()))
                    .Recall(),
                new EmptyScopes()
            ).Match(results => results, _ => AsyncEnumerable.Empty<UserPostSummary>())
                .CountAsync()
        );

    [Fact]
    public async Task Result_IsTheAnswerOfTheLastWarp_OfTwoForOneQuery() =>
        Assert.Equal(
            42,
            await new JoinedWarps(
                new GivenPostCountWarp(41)
                    .AsWarps(),
                new GivenPostCountWarp(42)
                    .AsWarps()
            ).Result(
                new PostCountQuery(Guid.NewGuid()),
                new DeterminismVerifyingMemory(new RamMemory(new ExampleBlueprint()))
                    .Recall(),
                new EmptyScopes()
            ).Match(result => result, _ => Task.FromResult(-1))
        );

    [Fact]
    public async Task Results_AreTheAnswerOfTheLastWarp_OfTwoForOneQuery() =>
        Assert.Equal(
            ["last"],
            await new JoinedWarps(
                new GivenAllPostsWarp(new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch))
                    .AsWarps(),
                new GivenAllPostsWarp(new Post(Guid.NewGuid(), Guid.NewGuid(), "last", 0, DateTime.UnixEpoch))
                    .AsWarps()
            ).Results(
                new AllPostsQuery(),
                new DeterminismVerifyingMemory(new RamMemory(new ExampleBlueprint()))
                    .Recall(),
                new EmptyScopes()
            ).Match(results => results, _ => AsyncEnumerable.Empty<Post>())
                .Select(post => post.Content)
                .ToListAsync()
        );

    [Fact]
    public void Results_AreNone_ForAQueryOfNoPart() =>
        Assert.True(
            new JoinedWarps(
                new GivenPostCountWarp(41)
                    .AsWarps(),
                new BlankUserFeedWarp()
                    .AsWarps()
            ).Results(
                new AllPostsQuery(),
                new DeterminismVerifyingMemory(new RamMemory(new ExampleBlueprint()))
                    .Recall(),
                new EmptyScopes()
            ).Match(_ => false, none => true)
        );
}
