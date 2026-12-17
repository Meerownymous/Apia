using Apia.Memory.Scope;
using Apia.Tests.Entities;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Scope;

public sealed class ChangeForbiddingScopesTests
{
    [Fact]
    public void Scope_LetsTheEntityBeRead_WhereTheGivenScopesDo()
    {
        var author = Guid.NewGuid();

        Assert.True(
            new ChangeForbiddingScopes(
                new StatedAuthorScopes(author)
            ).Scope<Post>()
                .Match(
                    scope =>
                        scope.CanRead(
                            new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UnixEpoch)
                        ),
                    _ => false
                )
        );
    }

    [Fact]
    public void Scope_ForbidsSaving_WhereTheGivenScopesAllowIt()
    {
        var author = Guid.NewGuid();

        Assert.False(
            new ChangeForbiddingScopes(
                new StatedAuthorScopes(author)
            ).Scope<Post>()
                .Match(
                    scope =>
                        scope.CanWrite(
                            new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UnixEpoch)
                        ),
                    _ => true
                )
        );
    }

    [Fact]
    public void Scope_IsNone_WhereTheGivenScopesCoverNothing() =>
        Assert.False(
            new ChangeForbiddingScopes(
                new EmptyScopes()
            ).Scope<Post>()
                .Match(scope => true, _ => false)
        );
}
