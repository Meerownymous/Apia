using Apia.Composition;
using Apia.Identity;
using Apia.Ram;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>Where the process as a storage differs from a durable one.</summary>
public sealed class RamStorageTests
{
    [Fact]
    public async Task Memory_StartsEmpty_WhateverAnEarlierOneHolds()
    {
        var blueprint = new Blueprint(
            new IdentityFor<User>(user => user.UserId)
        );
        var storage = new RamStorage();
        var ada = new User(Guid.NewGuid(), "Ada");
        var branch = blueprint.In(storage)
            .Branches()
            .Branch();
        await branch.Save(ada);
        await branch.Commit();

        Assert.True(
            await blueprint.In(storage)
                .Recall()
                .Vault<User>()
                .Entity(ada.UserId)
                .Match(_ => false, _ => true)
        );
    }
}
