using System.Linq.Expressions;
using Apia.Identity;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Identity;

public sealed class JoinedIdentitiesTests
{
    [Fact]
    public void Identity_StatesTheMemberOfEveryPart()
    {
        var joinedIdentities = new JoinedIdentities(
            new EntityIdentities<User>(user => user.UserId),
            new EntityIdentities<Post>(post => post.PostId)
        );

        Assert.Equal(
            ("user => user.UserId", "post => post.PostId"),
            (
                joinedIdentities.Identity<User>()
                    .Match(stated => stated.Expression.ToString(), _ => string.Empty),
                joinedIdentities.Identity<Post>()
                    .Match(stated => stated.Expression.ToString(), _ => string.Empty)
            )
        );
    }

    [Fact]
    public void Identity_StatesNoMember_WhenAComputingIdentityComesLater() =>
        Assert.False(
            new JoinedIdentities(
                new EntityIdentities<Post>(post => post.AuthorId),
                new EntityIdentities<Post>(new AsIdentity<Post>(post => post.PostId))
            ).Identity<Post>()
                .Match(stated => stated.Expression.Body.NodeType == ExpressionType.MemberAccess, none => true)
        );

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
            ).Of(comment)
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
        ).Identity<Post>();

        Assert.Empty(askedEntities);
    }
}
