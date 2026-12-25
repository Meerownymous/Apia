using Apia.Identity;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Identity;

/// <summary>Tests of identities that remember their first answer and give it again.</summary>
public sealed class RememberingIdentitiesTests
{
    [Fact]
    public void Identity_AsksOnceForAnEntity()
    {
        var askedEntities = new List<Type>();
        var identities = new RememberingIdentities(
            new RequestNotingIdentities(new ExampleIdentities(), askedEntities)
        );
        identities.Identity<User>();
        identities.Identity<User>();

        Assert.Single(askedEntities);
    }

    [Fact]
    public void Identity_TellsEntitiesApart()
    {
        var identities = new RememberingIdentities(
            new EntityIdentities<User>(user => user.UserId)
        );
        identities.Identity<User>();

        Assert.Equal(
            typeof(Post),
            identities.Identity<Post>()
                .Match(_ => typeof(User), none => none.Sought)
        );
    }
}
