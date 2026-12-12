using Apia.Memory.Scope;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Scope;

public sealed class ChangeForbiddingScopeTests
{
    [Fact]
    public void Includes_IsTrue_WhereTheGivenScopeIncludesTheEntity() =>
        Assert.True(
            new ChangeForbiddingScope<Post>(
                new UnrestrictedScope<Post>()
            ).Includes(
                new Post(Guid.NewGuid(), Guid.NewGuid(), "mine", 0, DateTime.UnixEpoch)
            )
        );

    [Fact]
    public void CanWrite_IsFalse_WhereTheGivenScopeAllowsIt() =>
        Assert.False(
            new ChangeForbiddingScope<Post>(
                new UnrestrictedScope<Post>()
            ).CanWrite(
                new Post(Guid.NewGuid(), Guid.NewGuid(), "mine", 0, DateTime.UnixEpoch)
            )
        );

    [Fact]
    public void CanDelete_IsFalse_WhereTheGivenScopeAllowsIt() =>
        Assert.False(
            new ChangeForbiddingScope<Post>(
                new UnrestrictedScope<Post>()
            ).CanDelete(
                new Post(Guid.NewGuid(), Guid.NewGuid(), "mine", 0, DateTime.UnixEpoch)
            )
        );
}
