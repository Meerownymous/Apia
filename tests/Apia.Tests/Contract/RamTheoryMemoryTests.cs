using Apia.Composition;
using Apia.Identity;
using Apia.Ram;
using Apia.Test.Shared.Theories;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>Where the process as a backend differs from a durable one.</summary>
public sealed class RamTheoryMemoryTests
{
    [Fact]
    public async Task Memory_StartsEmpty_WhateverAnEarlierOneHolds()
    {
        var blueprint = new Blueprint(
            new IdentityFor<User>(user => user.UserId)
        );
        var backend = new RamTheoryMemory();
        var ada = new User(Guid.NewGuid(), "Ada");
        var branch = blueprint.In(backend)
            .Branches()
            .Branch();
        await branch.Save(ada);
        await branch.Commit();

        Assert.True(
            await blueprint.In(backend)
                .Entity<User>(ada.UserId)
                .Match(_ => false, _ => true)
        );
    }
}
