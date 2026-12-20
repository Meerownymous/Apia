using Apia.Tests.Entities;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Scope;

/// <summary>A scope stated once reads, saves, removes and filters by that one statement.</summary>
public sealed class ScopeEnvelopeTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CanRead_FollowsTheStatement(bool own) =>
        Assert.Equal(
            own,
            new StatedAuthorScope(Guid.Empty)
                .CanRead(
                    new Post(Guid.NewGuid(), own ? Guid.Empty : Guid.NewGuid(), "Hello", 0, DateTime.UtcNow)
                )
        );

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CanWrite_FollowsTheStatement(bool own) =>
        Assert.Equal(
            own,
            new StatedAuthorScope(Guid.Empty)
                .CanWrite(
                    new Post(Guid.NewGuid(), own ? Guid.Empty : Guid.NewGuid(), "Hello", 0, DateTime.UtcNow)
                )
        );

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CanDelete_FollowsTheStatement(bool own) =>
        Assert.Equal(
            own,
            new StatedAuthorScope(Guid.Empty)
                .CanDelete(
                    new Post(Guid.NewGuid(), own ? Guid.Empty : Guid.NewGuid(), "Hello", 0, DateTime.UtcNow)
                )
        );

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Condition_FollowsTheStatement(bool own) =>
        Assert.Equal(
            own,
            new StatedAuthorScope(Guid.Empty)
                .Condition()
                .Match(
                    condition =>
                        condition.Compile()(
                            new Post(Guid.NewGuid(), own ? Guid.Empty : Guid.NewGuid(), "Hello", 0, DateTime.UtcNow)
                        ),
                    _ => !own
                )
        );
}
