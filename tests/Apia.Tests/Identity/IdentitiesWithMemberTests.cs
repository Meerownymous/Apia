using Apia.Composition;
using Apia.Identity;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Identity;

/// <summary>Identities given by the member holding the id.</summary>
public sealed class IdentitiesWithMemberTests
{
    [Fact]
    public void Identity_ReadsTheIdFromTheMember()
    {
        var user = new User(Guid.NewGuid(), "Ada");

        Assert.Equal(
            user.UserId,
            new GivenIdentity<User>(new EmptyIdentities().With<User>(each => each.UserId)).Of(user));
    }

    [Fact]
    public void NoteIdMembers_NamesEveryMemberGiven()
    {
        var noted = new List<string>();
        new EmptyIdentities()
            .With<User>(user => user.UserId)
            .With<Post>(post => post.PostId)
            .NoteIdMembers(new RecordedIdMembers(noted));

        Assert.Equal(new[] { "User: user => user.UserId", "Post: post => post.PostId" }, noted);
    }

    [Fact]
    public void NoteIdMembers_NamesTheLaterMember_WhenATypeIsGivenTwice()
    {
        var noted = new List<string>();
        new EmptyIdentities()
            .With<Comment>(comment => comment.PostId)
            .With<Comment>(comment => comment.CommentId)
            .NoteIdMembers(new RecordedIdMembers(noted));

        Assert.Equal(new[] { "Comment: comment => comment.CommentId" }, noted);
    }

    [Fact]
    public void NoteIdMembers_NamesNoMember_WhenAHandWrittenIdentityTakesItsPlace()
    {
        var noted = new List<string>();
        new EmptyIdentities()
            .With<Post>(post => post.AuthorId)
            .With(new PostId())
            .NoteIdMembers(new RecordedIdMembers(noted));

        Assert.Empty(noted);
    }

    [Fact]
    public void With_RefusesAnExpressionThatIsNoMemberOfTheEntity()
        => Assert.Throws<ArgumentException>(
            () => new EmptyIdentities().With<User>(user => Guid.Parse(user.Username)));

    [Fact]
    public void With_RefusesAMemberOfAnotherObject()
    {
        var other = new User(Guid.NewGuid(), "Grace");

        Assert.Throws<ArgumentException>(() => new EmptyIdentities().With<User>(user => other.UserId));
    }
}
