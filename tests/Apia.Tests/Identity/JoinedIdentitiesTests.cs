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
    public void Identity_StatesEveryMemberChained()
    {
        var chained = new EmptyIdentities()
            .With<User>(user => user.UserId)
            .With<Post>(post => post.PostId);

        Assert.Equal(
            ("user => user.UserId", "post => post.PostId"),
            (
                chained.Identity<User>()
                    .Match(stated => stated.ToString(), _ => string.Empty),
                chained.Identity<Post>()
                    .Match(stated => stated.ToString(), _ => string.Empty)
            )
        );
    }

    [Fact]
    public void Identity_ReadsTheLaterMember_WhenATypeIsGivenTwice()
    {
        var comment = new Comment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "hi", DateTime.UtcNow);

        Assert.Equal(
            comment.CommentId,
            new IdVerifyingIdentity<Comment>(
                new JoinedIdentities(
                    new EntityIdentities<Comment>(each => each.PostId),
                    new EntityIdentities<Comment>(each => each.CommentId)
                )
            )
                .Of(comment)
        );
    }

    [Fact]
    public void Identity_AsksNoFurtherThanTheLatestPartKnowingTheType()
    {
        var asked = new List<Type>();
        new JoinedIdentities(
            new TypeNotingIdentities(
                new EntityIdentities<User>(user => user.UserId),
                asked
            ),
            new EntityIdentities<Post>(post => post.PostId)
        )
            .Identity<Post>();

        Assert.Empty(asked);
    }
}
