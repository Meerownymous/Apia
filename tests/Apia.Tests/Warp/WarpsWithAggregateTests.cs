using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Warp;

/// <summary>Warps extended by an aggregate warp answer its query within the scopes they are handed.</summary>
public sealed class WarpsWithAggregateTests
{
    [Fact]
    public void Results_AreNone_ForAnotherAggregate() =>
        Assert.True(
            new EmptyWarps()
                .With(new BlankUserFeedWarp())
                .Results(
                    new AllPostsQuery(),
                    new DeterminismVerifyingMemory(
                        new RamMemory(new ExampleBlueprint())
                    ).Recall(),
                    new EmptyScopes()
                ).Match(_ => false, none => true)
        );

    [Fact]
    public async Task Results_LeaveOutWhatTheHandedScopesExclude() =>
        Assert.Empty(
            await new EmptyWarps()
                .With(
                    new GivenAllPostsWarp(
                        new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
                    )
                ).Results(
                    new AllPostsQuery(),
                    new DeterminismVerifyingMemory(
                        new RamMemory(new ExampleBlueprint())
                    ).Recall(),
                    new EmptyScopes()
                        .With(
                            new OwnerScope<Post>(post => post.AuthorId, Guid.NewGuid())
                        )
                ).Match(results => results, _ => AsyncEnumerable.Empty<Post>())
                .ToListAsync()
        );

    [Fact]
    public async Task Result_IsTheAnswerOfTheProjectionWarpTheyExtend() =>
        Assert.Equal(
            41,
            await new EmptyWarps()
                .With(
                    new GivenPostCountWarp(41)
                ).With(new BlankUserFeedWarp())
                .Result(
                    new PostCountQuery(Guid.NewGuid()),
                    new DeterminismVerifyingMemory(
                        new RamMemory(new ExampleBlueprint())
                    ).Recall(),
                    new EmptyScopes()
                ).Match(result => result, _ => Task.FromResult(-1))
        );
}
