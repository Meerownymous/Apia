using Apia.Memory.Blueprint;
using Apia.Test.Shared.Theories;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>Tests of what differs between the Ram backend and those that keep their data on a disk.</summary>
public sealed class RamTheoryMemoryTests
{
    [Fact]
    public async Task Memory_StartsEmpty_WhateverAnEarlierOneHolds()
    {
        var blueprint = new EntityBlueprint<User>(user => user.UserId);
        var backend = new RamTheoryMemory();
        var ada = new User(Guid.NewGuid(), "Ada");
        var branch = blueprint.In(backend)
            .NewBranch();
        await branch.Save(ada);
        await branch.Commit();

        Assert.True(
            await blueprint.In(backend)
                .Entities<User>()
                .Entity(ada.UserId)
                .Match(_ => false, notFound => true)
        );
    }
}
