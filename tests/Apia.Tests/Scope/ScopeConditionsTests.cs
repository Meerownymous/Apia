using Apia.Scope;
using Apia.Tests.Entities;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Scope;

/// <summary>The conditions the scopes state: the scope's own where it states one, every entity otherwise.</summary>
public sealed class ScopeConditionsTests
{
    [Fact]
    public void Condition_RefusesWhatTheScopeExcludes_WhenTheScopeStatesOne() =>
        Assert.False(
            new ScopeConditions(
                new EmptyScopes()
                    .With(
                        new ConditionedAuthorScope(Guid.NewGuid())
                    )
            )
                .Condition<Post>()
                .Statement()
                .Compile()(
                    new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
                )
        );

    [Fact]
    public void Condition_AdmitsWhatTheScopeExcludes_WhenTheScopeStatesNone() =>
        Assert.True(
            new ScopeConditions(
                new EmptyScopes()
                    .With(
                        new AuthorScope(Guid.NewGuid())
                    )
            )
                .Condition<Post>()
                .Statement()
                .Compile()(
                    new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
                )
        );

    [Fact]
    public void Condition_AdmitsEveryEntity_OfATypeNoScopeCovers() =>
        Assert.True(
            new ScopeConditions(
                new EmptyScopes()
                    .With(
                        new ConditionedAuthorScope(Guid.NewGuid())
                    )
            )
                .Condition<User>()
                .Statement()
                .Compile()(
                    new User(Guid.NewGuid(), "Ralph")
                )
        );
}
