using Apia.Query;
using Apia.Ram;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.Cost;

/// <summary>
/// What reading from a branch costs in the staged changes it reads over. A read used to fold what the
/// branch had staged into entities by id from scratch, so a branch holding fifty staged entities
/// resolved fifty ids on every read of every id — the product of what it staged and what it read. The
/// cost is counted in resolutions, because a clock ticks differently on another machine and a
/// resolution counts the same everywhere.
/// </summary>
public sealed class StagedReadTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    public async Task Branch_ResolvesEachStagedEntityOnce_HoweverManyIdsItReads(int read)
    {
        var resolved = new List<Guid>();
        var branch = new RamMemory(
                new RecordedIdentities(new ExampleIdentities(), resolved),
                new EmptyOverrides())
            .Branches().Branch();
        var staged = Enumerable.Range(0, 50)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        foreach (var post in staged)
            await branch.Save(post);
        resolved.Clear();
        foreach (var look in Enumerable.Range(0, read))
            await branch.Recall().Vault<Post>().Entity(Guid.NewGuid());

        Assert.Equal(staged.Count, resolved.Count);
    }
}
