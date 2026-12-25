using Apia.Test.Shared.Seeding;
using Apia.Tests.Entities;

namespace Apia.Tests.Seeding;

/// <summary>The given user, together with a post that says hello.</summary>
public sealed class GreetingUser(User user) : PlantableEnvelope(
    new Seed<User>(
        user,
        new BelongingPost("Hello")
    )
);
