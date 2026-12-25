using Apia.Memory.Scope;
using Apia.Tests.Entities;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Scope;

/// <summary>Tests of the condition that scopes give for an entity.</summary>
// Without a scope or a condition of its own, every entity satisfies it.
public sealed class IsInScopeTests
{
    [Fact]
    public void Statement_RefusesWhatTheScopeExcludes_WhenTheScopeStatesOne() =>
        Assert.False(
            new IsInScope<Post>(
                new OwnerScopes<Post>(post => post.AuthorId, Guid.NewGuid())
            ).Statement()
                .Compile()(
                    new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
                )
        );

    [Fact]
    public void Statement_AdmitsWhatTheScopeExcludes_WhenTheScopeStatesNone() =>
        Assert.True(
            new IsInScope<Post>(
                new AuthorScopes(Guid.NewGuid())
            ).Statement()
                .Compile()(
                    new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
                )
        );

    [Fact]
    public void Statement_AdmitsEveryEntity_NoScopeCovers() =>
        Assert.True(
            new IsInScope<User>(
                new OwnerScopes<Post>(post => post.AuthorId, Guid.NewGuid())
            ).Statement()
                .Compile()(
                    new User(Guid.NewGuid(), "Ralph")
                )
        );
}
