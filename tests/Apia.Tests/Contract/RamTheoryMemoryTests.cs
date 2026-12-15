using Apia.Memory.Blueprint;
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
