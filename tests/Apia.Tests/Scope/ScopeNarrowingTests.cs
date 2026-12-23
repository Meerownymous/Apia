using Apia.Memory.Scope;
using Apia.Tests.Entities;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Scope;

public sealed class ScopeNarrowingTests
{
    [Fact]
    public void Condition_IsAllIncluded_WhereNoScopeCoversTheEntity() =>
        Assert.True(
            new ScopeNarrowing<Post>(new EmptyScopes())
                .Condition()
                .Match(_ => false, allIncluded => true)
        );

    [Fact]
    public void Condition_IsAllIncluded_WhereTheScopeIsUnrestricted() =>
        Assert.True(
            new ScopeNarrowing<Post>(
                new EntityScopes<Post>(
                    new UnrestrictedScope<Post>()
                )
            ).Condition()
                .Match(_ => false, allIncluded => true)
        );

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Condition_FollowsTheStatementOfTheScope(bool own) =>
        Assert.Equal(
            own,
            new ScopeNarrowing<Post>(
                new StatedAuthorScopes(Guid.Empty)
            ).Condition()
                .Match(
                    condition =>
                        condition.Statement()
                            .Compile()(
                                new PostExample(own ? Guid.Empty : Guid.NewGuid())
                                    .Entity()
                            ),
                    _ => !own
                )
        );

    [Fact]
    public void Condition_IsMetByNoEntity_WhereTheScopeIncludesNone() =>
        Assert.False(
            new ScopeNarrowing<Post>(
                new EntityScopes<Post>(
                    new ForbiddingScope<Post>()
                )
            ).Condition()
                .Match(
                    condition =>
                        condition.Statement()
                            .Compile()(
                                new PostExample(Guid.NewGuid())
                                    .Entity()
                            ),
                    _ => true
                )
        );
}
