using System.Linq.Expressions;
using Apia.Memory.Entities;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Storing;

public sealed class EntityMembersTests
{
    [Fact]
    public void GivesTheMemberTheExpressionNames()
    {
        Expression<Func<Post, Guid>> named = post => post.PostId;

        Assert.Equal(
            ["PostId"],
            new EntityMembers(named.Body)
                .Select(member => member.Name)
        );
    }

    [Fact]
    public void GivesAMemberConvertedToAnObject()
    {
        Expression<Func<Post, object>> named = post => post.LikeCount;

        Assert.Equal(
            ["LikeCount"],
            new EntityMembers(named.Body)
                .Select(member => member.Name)
        );
    }

    [Fact]
    public void GivesEachMemberOfAnAnonymousObject()
    {
        Expression<Func<Post, object>> named = post => new { post.AuthorId, post.PostId };

        Assert.Equal(
            ["AuthorId", "PostId"],
            new EntityMembers(named.Body)
                .Select(member => member.Name)
        );
    }

    [Fact]
    public void GivesNothing_WhereOneMemberIsComputed()
    {
        Expression<Func<Post, object>> named = post => new { post.AuthorId, Liked = post.LikeCount + 1 };

        Assert.Equal(
            [],
            new EntityMembers(named.Body)
                .Select(member => member.Name)
        );
    }

    [Fact]
    public void GivesNothing_ForAMemberOfAMember()
    {
        Expression<Func<Post, int>> named = post => post.Content.Length;

        Assert.Equal(
            [],
            new EntityMembers(named.Body)
                .Select(member => member.Name)
        );
    }

    [Fact]
    public void GivesAMemberConvertedToAnInterface()
    {
        Expression<Func<Post, object>> named = post => (IComparable)post.LikeCount;

        Assert.Equal(
            ["LikeCount"],
            new EntityMembers(named.Body)
                .Select(member => member.Name)
        );
    }
}
