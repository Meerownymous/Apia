using Apia.Identity;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Identity;

/// <summary>The identity of one entity type, given by the member holding the id.</summary>
public sealed class IdentityForTests
{
    [Fact]
    public void Identity_ReadsTheIdFromTheMember()
    {
        var user = new User(Guid.NewGuid(), "Ada");

        Assert.Equal(
            user.UserId,
            new GivenIdentity<User>(
                new IdentityFor<User>(each => each.UserId)
            )
                .Of(user)
        );
    }

    [Fact]
    public void Identity_AnswersNone_ForAnotherType() =>
        Assert.True(
            new IdentityFor<User>(user => user.UserId)
                .Identity<Post>()
                .Match(_ => false, _ => true)
        );

    [Fact]
    public void Identity_NamesTheTypeItHasNoneFor() =>
        Assert.Equal(
            typeof(Post),
            new IdentityFor<User>(user => user.UserId)
                .Identity<Post>()
                .Match(_ => typeof(User), none => none.Sought)
        );

    [Fact]
    public void Identity_StatesItsMember() =>
        Assert.Equal(
            "user => user.UserId",
            new IdentityFor<User>(user => user.UserId)
                .Identity<User>()
                .Match(stated => stated.ToString(), _ => string.Empty)
        );

    [Fact]
    public void Identity_RefusesAnExpressionThatIsNoMemberOfTheEntity() =>
        Assert.Throws<ArgumentException>(() =>
            new IdentityFor<User>(user => Guid.Parse(user.Username))
                .Identity<User>()
        );

    [Fact]
    public void Identity_RefusesAMemberOfAnotherObject()
    {
        var other = new User(Guid.NewGuid(), "Grace");

        Assert.Throws<ArgumentException>(() =>
            new IdentityFor<User>(_ => other.UserId)
                .Identity<User>()
        );
    }
}
