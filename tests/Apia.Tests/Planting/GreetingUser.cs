using Apia.Test.Shared.Planting;
using Apia.Tests.Entities;

namespace Apia.Tests.Planting;

/// <summary>User with a post that says hello.</summary>
public sealed class GreetingUser(User user) : PlantableEnvelope(
    new PlantableEntity<User>(
        user,
        new BelongingPost("Hello")
    )
);
