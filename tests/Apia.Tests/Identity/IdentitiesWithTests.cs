using System.Linq.Expressions;
using Apia.Composition;
using Apia.Identity;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Identity;

/// <summary>Identities extended by a hand-written one.</summary>
public sealed class IdentitiesWithTests
{
    [Fact]
    public void Identity_StatesNoMember_WhenAHandWrittenIdentityTakesItsPlace() =>
        Assert.False(
            new EmptyIdentities()
                .With<Post>(post => post.AuthorId)
                .With(new PostIdentity())
                .Identity<Post>()
                .Match(stated => stated.Body is MemberExpression, _ => true)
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
            )
                .Of(post)
        );
    }
}
