using Apia.Composition;
using Apia.Identity;
using Apia.Test.Shared.Theories;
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
}
