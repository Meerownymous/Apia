using Apia.Identity;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Identity;

/// <summary>The identity of entities, given by the member holding the id.</summary>
public sealed class EntityIdentitiesTests
{
    [Fact]
    public void Identity_ReadsTheIdFromTheMember()
    {
        var user = new User(Guid.NewGuid(), "Ada");

        Assert.Equal(
            user.UserId,
            new IdVerifyingIdentity<User>(
                new EntityIdentities<User>(each => each.UserId)
            )
                .Of(user)
        );
    }

    [Fact]
    public void Identity_AnswersNone_ForAnotherEntity() =>
        Assert.True(
            new EntityIdentities<User>(user => user.UserId)
                .Identity<Post>()
                .Match(_ => false, none => true)
        );

    [Fact]
    public void Identity_NamesTheEntityItHasNoneFor() =>
        Assert.Equal(
            typeof(Post),
            new EntityIdentities<User>(user => user.UserId)
                .Identity<Post>()
                .Match(_ => typeof(User), none => none.Sought)
        );

    [Fact]
    public void Identity_StatesItsMember() =>
        Assert.Equal(
            "user => user.UserId",
            new EntityIdentities<User>(user => user.UserId)
                .Identity<User>()
                .Match(stated => stated.Expression.ToString(), _ => string.Empty)
        );

    [Fact]
    public void Identity_CompilesItsMemberOnce()
    {
        var identities = new EntityIdentities<User>(user => user.UserId);

        Assert.Equal(
            identities.Identity<User>(),
            identities.Identity<User>()
        );
    }

    [Fact]
    public void Identity_RefusesAnExpressionThatIsNoMemberOfTheEntity() =>
        Assert.Throws<ArgumentException>(() =>
            new EntityIdentities<User>(user => Guid.Parse(user.Username))
                .Identity<User>()
        );

    [Fact]
    public void Identity_RefusesAMemberOfAnotherObject()
    {
        var otherUser = new User(Guid.NewGuid(), "Grace");

        Assert.Throws<ArgumentException>(() =>
            new EntityIdentities<User>(_ => otherUser.UserId)
                .Identity<User>()
        );
    }
}
