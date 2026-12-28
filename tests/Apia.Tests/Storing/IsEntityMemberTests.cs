using System.Linq.Expressions;
using Apia.Memory.Entities;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Storing;

public sealed class IsEntityMemberTests
{
    [Fact]
    public void Holds_ForAMember()
    {
        Expression<Func<Post, object>> named = post => post.PostId;

        Assert.True(
            new IsEntityMember(named.Body)
                .Holds()
        );
    }

    [Fact]
    public void Fails_ForAComputedValue()
    {
        Expression<Func<Post, object>> named = post => post.LikeCount + 1;

        Assert.False(
            new IsEntityMember(named.Body)
                .Holds()
        );
    }

    [Fact]
    public void Fails_ForSeveralMembers()
    {
        Expression<Func<Post, object>> named = post => new { post.AuthorId, post.PostId };

        Assert.False(
            new IsEntityMember(named.Body)
                .Holds()
        );
    }
}
