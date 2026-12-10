using Apia.Memory.Scope;
using Apia.Tests.Entities;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Scope;

/// <summary>The condition the scopes state for entities: the scope's own where it states one, every entity otherwise.</summary>
public sealed class IsInScopeTests
{
    [Fact]
    public void Statement_RefusesWhatTheScopeExcludes_WhenTheScopeStatesOne() =>
        Assert.False(
            new IsInScope<Post>(
                new EmptyScopes()
                    .With(
                        new ConditionedAuthorScope(Guid.NewGuid())
                    )
            )
                .Statement()
                .Compile()(
                    new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
                )
        );

    [Fact]
    public void Statement_AdmitsWhatTheScopeExcludes_WhenTheScopeStatesNone() =>
        Assert.True(
            new IsInScope<Post>(
                new EmptyScopes()
                    .With(
                        new AuthorScope(Guid.NewGuid())
                    )
            )
                .Statement()
                .Compile()(
                    new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
                )
        );

    [Fact]
    public void Statement_AdmitsEveryEntity_OfATypeNoScopeCovers() =>
        Assert.True(
            new IsInScope<User>(
                new EmptyScopes()
                    .With(
                        new ConditionedAuthorScope(Guid.NewGuid())
                    )
            )
                .Statement()
                .Compile()(
                    new User(Guid.NewGuid(), "Ralph")
                )
        );
}
