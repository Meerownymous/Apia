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
        var chainedIdentities = new EmptyIdentities()
            .With<User>(user => user.UserId)
            .With<Post>(post => post.PostId);

        Assert.Equal(
            ("user => user.UserId", "post => post.PostId"),
            (
                chainedIdentities.Identity<User>()
                    .Match(stated => stated.Expression.ToString(), _ => string.Empty),
                chainedIdentities.Identity<Post>()
                    .Match(stated => stated.Expression.ToString(), _ => string.Empty)
            )
        );
    }

    [Fact]
    public void Identity_ReadsTheLaterMember_WhenAnEntityIsGivenTwice()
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
    public void Identity_AsksNoFurtherThanTheLatestPartKnowingTheEntity()
    {
        var askedEntities = new List<Type>();
        new JoinedIdentities(
            new RequestNotingIdentities(
                new EntityIdentities<User>(user => user.UserId),
                askedEntities
            ),
            new EntityIdentities<Post>(post => post.PostId)
        )
            .Identity<Post>();

        Assert.Empty(askedEntities);
    }
}
