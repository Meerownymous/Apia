using Apia.Memory.Scope;
using Apia.Tests.Entities;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Scope;

/// <summary>Scopes extended by one rule cover the entity of that rule and all that the scopes they extend cover.</summary>
public sealed class ScopesWithTests
{
    [Fact]
    public void Scope_IsThereForTheEntityOfItsRule() =>
        Assert.True(
            new EmptyScopes()
                .With(
                    new AuthorScope(Guid.NewGuid())
                ).Scope<Post>()
                .Match(scope => true, _ => false)
        );

    [Fact]
    public void Scope_IsNone_ForAnEntityWithoutARule() =>
        Assert.False(
            new EmptyScopes()
                .With(
                    new AuthorScope(Guid.NewGuid())
                ).Scope<User>()
                .Match(scope => true, _ => false)
        );
}
