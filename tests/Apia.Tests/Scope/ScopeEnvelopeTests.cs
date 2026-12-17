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
                    PostOf(own)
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
                    PostOf(own)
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
                    PostOf(own)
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
                            PostOf(own)
                        ),
                    _ => !own
                )
        );

    /// <summary>A post of the author with the empty id, or of someone else.</summary>
    private static Post PostOf(bool own) =>
        new(Guid.NewGuid(), own ? Guid.Empty : Guid.NewGuid(), "Hello", 0, DateTime.UtcNow);
}
