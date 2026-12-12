using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Ram;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.Cost;

/// <summary>What a read from a branch costs in the changes it has staged, counted in resolutions.</summary>
public sealed class StagedReadTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    public async Task Branch_ResolvesEachStagedEntityOnce_HoweverManyIdsItReads(int read)
    {
        var resolvedIds = new List<Guid>();
        var branch = new DeterminismVerifyingMemory(
            new RamMemory(
                new EntityBlueprint<Post>(
                    new IdNotingIdentity<Post>(new PostIdentity(), resolvedIds)
                )
            )
        )
            .Branches()
            .Branch();
        var staged = Enumerable.Range(0, 50)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        foreach (var post in staged)
            await branch.Save(post);
        foreach (var look in Enumerable.Range(0, read))
            await branch.Entity<Post>(Guid.NewGuid());

        Assert.Equal(staged.Count, resolvedIds.Count);
    }
}
