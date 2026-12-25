using System.Linq.Expressions;
using Apia.Identity;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Identity;

/// <summary>Tests of identities to which a hand-written one is added.</summary>
public sealed class IdentitiesWithTests
{
    [Fact]
    public void Identity_StatesNoMember_WhenAComputingIdentityTakesItsPlace() =>
        Assert.False(
            new EmptyIdentities()
                .With<Post>(post => post.AuthorId)
                .With(
                    new AsIdentity<Post>(post => post.PostId)
                ).Identity<Post>()
                .Match(stated => stated.Expression.Body.NodeType == ExpressionType.MemberAccess, none => true)
        );

    [Fact]
    public void Identity_StatesTheMember_OfAnIdentityClassNamingOne() =>
        Assert.Equal(
            "PostId",
            new EmptyIdentities()
                .With(new PostIdentity())
                .Identity<Post>()
                // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1021
                .Match(stated => ((MemberExpression)stated.Expression.Body).Member.Name, _ => string.Empty)
#pragma warning restore STRICT1021
        );

    [Fact]
    public void Identity_ReadsTheIdThroughTheHandWrittenIdentity()
    {
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "hi", 0, DateTime.UnixEpoch);

        Assert.Equal(
            post.PostId,
            new IdVerifyingIdentity<Post>(
                new EmptyIdentities()
                    .With(new PostIdentity())
            ).Of(post)
        );
    }
}
