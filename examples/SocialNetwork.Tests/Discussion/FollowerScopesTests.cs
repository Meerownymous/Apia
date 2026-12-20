using Apia.Memory.Scope;
using SocialNetwork.Discussion;
using SocialNetwork.Discussion.UseCases.Posts;
using Xunit;

namespace SocialNetwork.Tests.Discussion;

public sealed class FollowerScopesTests
{
    [Fact]
    public void CanRead_IsTrue_ForAPostForEveryone() =>
        Assert.True(
            new EntityScope<Post>(
                new FollowerScopes(Guid.NewGuid(), [])
            ).CanRead(
                new Post(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "Hello",
                    new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc),
                    Audience.Everyone
                )
            )
        );

    [Fact]
    public void CanRead_IsTrue_ForAPostForTheFollowersOfAnAuthorTheMemberFollows()
    {
        var graceId = Guid.NewGuid();

        Assert.True(
            new EntityScope<Post>(
                new FollowerScopes(Guid.NewGuid(), [graceId])
            ).CanRead(
                new Post(
                    Guid.NewGuid(),
                    graceId,
                    "Hello",
                    new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc),
                    Audience.Followers
                )
            )
        );
    }

    [Fact]
    public void CanRead_IsTrue_ForAPostForTheFollowersOfTheMember()
    {
        var adaId = Guid.NewGuid();

        Assert.True(
            new EntityScope<Post>(
                new FollowerScopes(adaId, [])
            ).CanRead(
                new Post(
                    Guid.NewGuid(),
                    adaId,
                    "Hello",
                    new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc),
                    Audience.Followers
                )
            )
        );
    }

    [Fact]
    public void CanRead_IsFalse_ForAPostForTheFollowersOfAnAuthorTheMemberDoesNotFollow() =>
        Assert.False(
            new EntityScope<Post>(
                new FollowerScopes(Guid.NewGuid(), [Guid.NewGuid()])
            ).CanRead(
                new Post(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "Hello",
                    new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc),
                    Audience.Followers
                )
            )
        );

    [Fact]
    public void Condition_IsFalse_ForAPostForTheFollowersOfAnAuthorTheMemberDoesNotFollow() =>
        Assert.False(
            new EntityScope<Post>(
                new FollowerScopes(Guid.NewGuid(), [Guid.NewGuid()])
            ).Condition()
                .Match(
                    condition =>
                        condition.Compile()(
                            new Post(
                                Guid.NewGuid(),
                                Guid.NewGuid(),
                                "Hello",
                                new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc),
                                Audience.Followers
                            )
                        ),
                    _ => true
                )
        );

    [Fact]
    public void CanWrite_IsFalse_ForAPostOfAnotherAuthor() =>
        Assert.False(
            new EntityScope<Post>(
                new FollowerScopes(Guid.NewGuid(), [])
            ).CanWrite(
                new Post(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "Hello",
                    new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc),
                    Audience.Everyone
                )
            )
        );
}
