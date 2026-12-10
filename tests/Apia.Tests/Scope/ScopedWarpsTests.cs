using Apia.Composition;
using Apia.Query;
using Apia.Scope;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Scope;

/// <summary>Warps behind a scope name a warp's types only where that warp answers inside the scope.</summary>
public sealed class ScopedWarpsTests
{
    [Fact]
    public void ReadTypes_AreNone_WhenTheProjectionsWarpNamesAScopedType() =>
        Assert.True(
            new ScopedWarps(
                new EmptyWarps()
                    .With(
                        new HandWrittenPostCount(41)
                    ),
                new EmptyScopes()
                    .With(
                        new AuthorScope(Guid.NewGuid())
                    )
            )
                .ReadTypes(
                    new PostCountQuery(Guid.NewGuid())
                )
                .Match(_ => false, _ => true)
        );

    [Fact]
    public void ReadTypes_AreTheWarps_WhenTheAggregatesWarpNamesOnlyTheScopedTypeItReturns() =>
        Assert.Equal(
            new[] { typeof(Post) },
            new ScopedWarps(
                new EmptyWarps()
                    .With(
                        new HandWrittenAllPosts(
                            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
                        )
                    ),
                new EmptyScopes()
                    .With(
                        new ConditionedAuthorScope(Guid.NewGuid())
                    )
            )
                .ReadTypes(new AllPostsQuery())
                .Match(named => named, _ => Type.EmptyTypes)
        );

    [Fact]
    public void ReadTypes_AreNone_WhenTheScopeOfTheResultTypeStatesNoCondition() =>
        Assert.True(
            new ScopedWarps(
                new EmptyWarps()
                    .With(
                        new HandWrittenAllPosts(
                            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
                        )
                    ),
                new EmptyScopes()
                    .With(
                        new AuthorScope(Guid.NewGuid())
                    )
            )
                .ReadTypes(new AllPostsQuery())
                .Match(_ => false, _ => true)
        );

    [Fact]
    public void ReadTypes_AreNone_WhenTheAggregatesWarpNamesAScopedTypeItDoesNotReturn() =>
        Assert.True(
            new ScopedWarps(
                new EmptyWarps()
                    .With(new HandWrittenUserFeed()),
                new EmptyScopes()
                    .With(
                        new AuthorScope(Guid.NewGuid())
                    )
            )
                .ReadTypes(
                    new UserFeedQuery(Guid.NewGuid(), 3)
                )
                .Match(_ => false, _ => true)
        );
}
