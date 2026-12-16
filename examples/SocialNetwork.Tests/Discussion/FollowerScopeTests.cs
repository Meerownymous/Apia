using SocialNetwork.Discussion;
using SocialNetwork.Discussion.UseCases.Posts;
using Xunit;

namespace SocialNetwork.Tests.Discussion;

public sealed class FollowerScopeTests
{
    [Fact]
    public void CanRead_IsTrue_ForAPostForEveryone() =>
        Assert.True(
            new FollowerScope(Guid.NewGuid(), [])
                .CanRead(
                    Greeting(Guid.NewGuid(), Audience.Everyone)
                )
        );

    [Fact]
    public void CanRead_IsTrue_ForAPostForTheFollowersOfAnAuthorTheMemberFollows()
    {
        var graceId = Guid.NewGuid();

        Assert.True(
            new FollowerScope(Guid.NewGuid(), [graceId])
                .CanRead(
                    Greeting(graceId, Audience.Followers)
                )
        );
    }

    [Fact]
    public void CanRead_IsTrue_ForAPostForTheFollowersOfTheMember()
    {
        var adaId = Guid.NewGuid();

        Assert.True(
            new FollowerScope(adaId, [])
                .CanRead(
                    Greeting(adaId, Audience.Followers)
                )
        );
    }

    [Fact]
    public void CanRead_IsFalse_ForAPostForTheFollowersOfAnAuthorTheMemberDoesNotFollow() =>
        Assert.False(
            new FollowerScope(Guid.NewGuid(), [Guid.NewGuid()])
                .CanRead(
                    Greeting(Guid.NewGuid(), Audience.Followers)
                )
        );

    [Fact]
    public void Condition_IsFalse_ForAPostForTheFollowersOfAnAuthorTheMemberDoesNotFollow() =>
        Assert.False(
            new FollowerScope(Guid.NewGuid(), [Guid.NewGuid()])
                .Condition()
                .Match(
                    condition =>
                        condition.Compile()(
                            Greeting(Guid.NewGuid(), Audience.Followers)
                        ),
                    _ => true
                )
        );

    [Fact]
    public void CanWrite_IsFalse_ForAPostOfAnotherAuthor() =>
        Assert.False(
            new FollowerScope(Guid.NewGuid(), [])
                .CanWrite(
                    Greeting(Guid.NewGuid(), Audience.Everyone)
                )
        );

    /// <summary>A post that says hello, by the given author for the audience.</summary>
    private static Post Greeting(Guid authorId, Audience audience) =>
        new(
            Guid.NewGuid(),
            authorId,
            "Hello",
            new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc),
            audience
        );
}
