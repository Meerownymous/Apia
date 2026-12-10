using Apia.Memory.Scope;
using Apia.Tests.Entities;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Scope;

/// <summary>Scopes extended by one rule cover the entities of that rule and all that the scopes they extend cover.</summary>
public sealed class ScopesWithTests
{
    [Fact]
    public void Covers_TheTypeOfItsRule() =>
        Assert.True(
            new EmptyScopes()
                .With(
                    new AuthorScope(Guid.NewGuid())
                )
                .Covers(typeof(Post))
        );

    [Fact]
    public void Covers_NoTypeWithoutARule() =>
        Assert.False(
            new EmptyScopes()
                .With(
                    new AuthorScope(Guid.NewGuid())
                )
                .Covers(typeof(User))
        );
}
