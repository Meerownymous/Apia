using Apia.Composition;
using Apia.Identity;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Identity;

/// <summary>A blueprint as the identities it lists.</summary>
public sealed class BlueprintTests
{
    [Fact]
    public void Identity_ReadsTheIdFromTheListedMember()
    {
        var user = new User(Guid.NewGuid(), "Ada");

        Assert.Equal(
            user.UserId,
            new GivenIdentity<User>(
                new Blueprint(
                    new IdentityFor<User>(each => each.UserId)
                )
            )
                .Of(user)
        );
    }

    [Fact]
    public void NoteIdMembers_NamesEveryListedMember()
    {
        var noted = new List<string>();
        new Blueprint(
            new IdentityFor<User>(user => user.UserId),
            new IdentityFor<Post>(post => post.PostId)
        )
            .NoteIdMembers(
                new RecordedIdMembers(noted)
            );

        Assert.Equal(new[] { "User: user => user.UserId", "Post: post => post.PostId" }, noted);
    }
}
