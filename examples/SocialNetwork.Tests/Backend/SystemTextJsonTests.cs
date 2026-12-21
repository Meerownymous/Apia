using SocialNetwork.Backend;
using SocialNetwork.SocialGraph.UseCases.Follows;
using Xunit;

namespace SocialNetwork.Tests.Backend;

public sealed class SystemTextJsonTests
{
    [Fact]
    public void Entity_AnswersTheEntity_ThatTheJsonHolds()
    {
        var follow = new Follow(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        Assert.Equal(
            follow,
            new SystemTextJson<Follow>()
                .Entity(
                    $$"""{"FollowId":"{{follow.FollowId}}","FollowerId":"{{follow.FollowerId}}","FollowedId":"{{follow.FollowedId}}"}"""
                )
        );
    }

    [Fact]
    public void Entity_RefusesJsonNull_NamingTheEntity() =>
        Assert.Equal(
            "A follow was stored as JSON null.",
            Assert.Throws<InvalidOperationException>(() =>
                new SystemTextJson<Follow>()
                    .Entity("null")
            ).Message
        );
}
