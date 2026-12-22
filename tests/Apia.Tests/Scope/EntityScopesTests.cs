using Apia.Memory.Blobs;
using Apia.Memory.Scope;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Scope;

public sealed class EntityScopesTests
{
    [Fact]
    public void Scope_IsTheGivenScope_ForItsEntity()
    {
        var scope = new UnrestrictedScope<Post>();

        Assert.Same(
            scope,
            new EntityScopes<Post>(scope)
                .Scope<Post>()
                .Match(given => given, _ => throw new InvalidOperationException("None"))
        );
    }

    [Fact]
    public void Scope_IsNone_ForAnotherEntity() =>
        Assert.False(
            new EntityScopes<Post>(post => true)
                .Scope<User>()
                .Match(scope => true, _ => false)
        );

    [Fact]
    public void Scope_LetsABlobBeRead_WhereItsDetailsMayBeRead()
    {
        var owner = Guid.NewGuid();

        Assert.True(
            new EntityScopes<Scan>(scan => scan.OwnerId == owner)
                .Scope<IBlob<Scan>>()
                .Match(
                    scope =>
                        scope.CanRead(
                            new ScanBlob(owner)
                        ),
                    _ => false
                )
        );
    }

    [Fact]
    public void Scope_HidesABlob_WhereItsDetailsAreHidden() =>
        Assert.False(
            new EntityScopes<Scan>(scan => scan.OwnerId == Guid.NewGuid())
                .Scope<IBlob<Scan>>()
                .Match(
                    scope =>
                        scope.CanRead(
                            new ScanBlob(Guid.NewGuid())
                        ),
                    _ => true
                )
        );
}
