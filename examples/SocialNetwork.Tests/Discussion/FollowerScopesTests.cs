using Apia.Memory.Scope;
using SocialNetwork.Discussion;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Tests.Scenarios;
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
                new GreetingPostExample(Guid.NewGuid(), Audience.Everyone)
                    .Entity()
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
                new GreetingPostExample(graceId, Audience.Followers)
                    .Entity()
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
                new GreetingPostExample(adaId, Audience.Followers)
                    .Entity()
            )
        );
    }

    [Fact]
    public void CanRead_IsFalse_ForAPostForTheFollowersOfAnAuthorTheMemberDoesNotFollow() =>
        Assert.False(
            new EntityScope<Post>(
                new FollowerScopes(Guid.NewGuid(), [Guid.NewGuid()])
            ).CanRead(
                new GreetingPostExample(Guid.NewGuid(), Audience.Followers)
                    .Entity()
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
                        condition.Statement()
                            .Compile()(
                                new GreetingPostExample(Guid.NewGuid(), Audience.Followers)
                                    .Entity()
                            ),
                    _ => true,
                    _ => true,
                    _ => true
                )
        );

    [Fact]
    public void CanWrite_IsFalse_ForAPostOfAnotherAuthor() =>
        Assert.False(
            new EntityScope<Post>(
                new FollowerScopes(Guid.NewGuid(), [])
            ).CanWrite(
                new GreetingPostExample(Guid.NewGuid(), Audience.Everyone)
                    .Entity()
            )
        );
}
