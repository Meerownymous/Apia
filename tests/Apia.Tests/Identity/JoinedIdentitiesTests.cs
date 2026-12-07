using Apia.Composition;
using Apia.Identity;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Identity;

/// <summary>Several identities as one, whether listed or chained with <c>With</c>.</summary>
public sealed class JoinedIdentitiesTests
{
    [Fact]
    public void NoteIdMembers_NamesEveryMemberGiven()
    {
        var noted = new List<string>();
        new EmptyIdentities()
            .With<User>(user => user.UserId)
            .With<Post>(post => post.PostId)
            .NoteIdMembers(
                new RecordedIdMembers(noted)
            );

        Assert.Equal(new[] { "User: user => user.UserId", "Post: post => post.PostId" }, noted);
    }

    [Fact]
    public void Identity_ReadsTheLaterMember_WhenATypeIsGivenTwice()
    {
        var comment = new Comment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "hi", DateTime.UtcNow);

        Assert.Equal(
            comment.CommentId,
            new GivenIdentity<Comment>(
                new JoinedIdentities(
                    new IdentityFor<Comment>(each => each.PostId),
                    new IdentityFor<Comment>(each => each.CommentId)
                )
            )
                .Of(comment)
        );
    }

    [Fact]
    public void NoteIdMembers_NamesTheLaterMember_WhenATypeIsGivenTwice()
    {
        var noted = new List<string>();
        new JoinedIdentities(
            new IdentityFor<Comment>(comment => comment.PostId),
            new IdentityFor<Comment>(comment => comment.CommentId)
        )
            .NoteIdMembers(
                new RecordedIdMembers(noted)
            );

        Assert.Equal(new[] { "Comment: comment => comment.CommentId" }, noted);
    }

    [Fact]
    public void Identity_AsksNoFurtherThanTheLatestPartKnowingTheType()
    {
        var asked = new List<Type>();
        new JoinedIdentities(
            new AskedIdentities(
                new IdentityFor<User>(user => user.UserId),
                asked
            ),
            new IdentityFor<Post>(post => post.PostId)
        )
            .Identity<Post>();

        Assert.Empty(asked);
    }
}
