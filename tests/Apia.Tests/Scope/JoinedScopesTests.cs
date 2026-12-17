using Apia.Memory.Blobs;
using Apia.Memory.Scope;
using Apia.Tests.Entities;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Scope;

public sealed class JoinedScopesTests
{
    [Fact]
    public void Scope_IsThere_ForTheEntityOfALaterScopes() =>
        Assert.True(
            new JoinedScopes(
                new AuthorScopes(Guid.NewGuid()),
                new UsernameScopes("ada")
            ).Scope<User>()
                .Match(scope => true, _ => false)
        );

    [Fact]
    public void Scope_IsNone_ForAnEntityNoScopesCover() =>
        Assert.False(
            new JoinedScopes(
                new AuthorScopes(Guid.NewGuid())
            ).Scope<User>()
                .Match(scope => true, _ => false)
        );

    [Fact]
    public void Scope_IsTheFirstGiven_WhereTwoCoverTheEntity()
    {
        var first = new UnrestrictedScope<Post>();

        Assert.Same(
            first,
            new JoinedScopes(
                new EntityScopes<Post>(first),
                new EntityScopes<Post>(new UnrestrictedScope<Post>())
            ).Scope<Post>()
                .Match(scope => scope, _ => throw new InvalidOperationException("None"))
        );
    }

    [Fact]
    public void Scope_IsTheOneGivenForBlobs_WhereTheScopesOfTheirDetailsComeFirst()
    {
        var blobs = new UnrestrictedScope<IBlob<Scan>>();

        Assert.Same(
            blobs,
            new JoinedScopes(
                new OwnerScopes<Scan>(scan => scan.OwnerId, Guid.NewGuid()),
                new EntityScopes<IBlob<Scan>>(blobs)
            ).Scope<IBlob<Scan>>()
                .Match(scope => scope, _ => throw new InvalidOperationException("None"))
        );
    }
}
