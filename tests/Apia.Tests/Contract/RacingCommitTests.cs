using Apia.Memory;
using Apia.Query;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>Tests of commits that run at the same moment.</summary>
// Of those that want the same entity or answer, one commits and the others are Stale and write nothing.
public sealed class RacingCommitTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsOneCommitted_WhenBranchesRaceToWriteOneEntity(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var commitCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var user = new User(Guid.NewGuid(), $"round-{round}");
            var seedingBranch = memory.NewBranch();
            await seedingBranch.Save(user);
            await seedingBranch.Commit();
            var racingMemorizing = Enumerable.Range(0, 8)
                .Select(_ =>
                    memory.NewBranch()
                ).ToList();
            foreach (var branch in racingMemorizing)
            {
                await branch.Entities<User>()
                    .Entity(user.UserId);
                await branch.Save(user with { Username = "racer" });
            }
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racingMemorizing
                .Select(branch => Task.Run(async () =>
                {
                    await release.Task;
                    return await branch.Commit();
                })).ToList();
            release.SetResult();
            commitCounts.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(committed => true, _ => false))
            );
        }

        Assert.Equal(new[] { 1 }, commitCounts.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsOneCommitted_WhenBranchesRaceToCreateOneId(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var commitCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var user = new User(Guid.NewGuid(), $"round-{round}");
            var racingMemorizing = Enumerable.Range(0, 8)
                .Select(_ =>
                    memory.NewBranch()
                ).ToList();
            foreach (var branch in racingMemorizing)
            {
                await branch.Entities<User>()
                    .Entity(user.UserId);
                await branch.Save(user);
            }
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racingMemorizing
                .Select(branch => Task.Run(async () =>
                {
                    await release.Task;
                    return await branch.Commit();
                })).ToList();
            release.SetResult();
            commitCounts.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(committed => true, _ => false))
            );
        }

        Assert.Equal(new[] { 1 }, commitCounts.Distinct());
    }
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsEveryOneCommitted_WhenBranchesRaceToWriteDistinctEntities(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var commitCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var racingMemorizing = Enumerable.Range(0, 8)
                .Select(_ =>
                    memory.NewBranch()
                ).ToList();
            foreach (var branch in racingMemorizing)
                await branch.Save(
                    new User(Guid.NewGuid(), $"round-{round}")
                );
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racingMemorizing
                .Select(branch => Task.Run(async () =>
                {
                    await release.Task;
                    return await branch.Commit();
                })).ToList();
            release.SetResult();
            commitCounts.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(committed => true, _ => false))
            );
        }

        Assert.Equal(new[] { 8 }, commitCounts.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsEveryOneCommitted_WhenBranchesRaceToCreateDistinctIdsTheyReadAsAbsent(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var commitCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var racingMemorizing = Enumerable.Range(0, 8)
                .Select(_ =>
                    memory.NewBranch()
                ).ToList();
            foreach (var branch in racingMemorizing)
            {
                var user = new User(Guid.NewGuid(), $"round-{round}");
                await branch.Entities<User>()
                    .Entity(user.UserId);
                await branch.Save(user);
            }
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racingMemorizing
                .Select(branch => Task.Run(async () =>
                {
                    await release.Task;
                    return await branch.Commit();
                })).ToList();
            release.SetResult();
            commitCounts.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(committed => true, _ => false))
            );
        }

        Assert.Equal(new[] { 8 }, commitCounts.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsEveryOneCommitted_WhenBranchesRaceToUpdateDistinctEntitiesTheyRead(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var commitCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var users = Enumerable.Range(0, 8)
                .Select(_ => new User(Guid.NewGuid(), $"round-{round}"))
                .ToList();
            var seedingBranch = memory.NewBranch();
            foreach (var user in users)
                await seedingBranch.Save(user);
            await seedingBranch.Commit();
            var racingMemorizing = users.Select(user => (Branch: memory.NewBranch(), User: user
            )).ToList();
            foreach (var (branch, user) in racingMemorizing)
            {
                await branch.Entities<User>()
                    .Entity(user.UserId);
                await branch.Save(user with { Username = "racer" });
            }
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racingMemorizing
                .Select(racer => Task.Run(async () =>
                {
                    await release.Task;
                    return await racer.Branch.Commit();
                })).ToList();
            release.SetResult();
            commitCounts.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(committed => true, _ => false))
            );
        }

        Assert.Equal(new[] { 8 }, commitCounts.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsOneCommitted_WhenBranchesEachWriteWhatTheOtherRead(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var commitCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var firstUser = new User(Guid.NewGuid(), $"round-{round}");
            var secondUser = new User(Guid.NewGuid(), $"round-{round}");
            var seedingBranch = memory.NewBranch();
            await seedingBranch.Save(firstUser);
            await seedingBranch.Save(secondUser);
            await seedingBranch.Commit();
            var readingFirst = memory.NewBranch();
            await readingFirst.Entities<User>()
                .Entity(firstUser.UserId);
            await readingFirst.Save(secondUser with { Username = "skewed" });
            var readingSecond = memory.NewBranch();
            await readingSecond.Entities<User>()
                .Entity(secondUser.UserId);
            await readingSecond.Save(firstUser with { Username = "skewed" });
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = new[] { readingFirst, readingSecond }
                .Select(branch => Task.Run(async () =>
                {
                    await release.Task;
                    return await branch.Commit();
                })).ToList();
            release.SetResult();
            commitCounts.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(committed => true, _ => false))
            );
        }

        Assert.Equal(new[] { 1 }, commitCounts.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_WritesNothing_WhenItReportsStale(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var writtenWhileStale = new List<Guid>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var contestedUser = new User(Guid.NewGuid(), $"round-{round}");
            var seedingBranch = memory.NewBranch();
            await seedingBranch.Save(contestedUser);
            await seedingBranch.Commit();
            // Half of the branches also compete for one entity, so some of them are Stale for a real reason.
            var racingMemorizing = Enumerable.Range(0, 8)
                .Select(index => (
                    Branch: memory.NewBranch(),
                    Own: new User(Guid.NewGuid(), "own"),
                    Contesting: index % 2 == 0
                )).ToList();
            foreach (var (branch, own, contesting) in racingMemorizing)
            {
                await branch.Entities<User>()
                    .Entity(own.UserId);
                await branch.Save(own);
                if (!contesting)
                    continue;
                await branch.Entities<User>()
                    .Entity(contestedUser.UserId);
                await branch.Save(contestedUser with { Username = "racer" });
            }
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racingMemorizing
                .Select(racer => Task.Run(async () =>
                {
                    await release.Task;
                    return (racer.Own, Outcome: await racer.Branch.Commit());
                })).ToList();
            release.SetResult();
            foreach (var (own, _) in
                (await Task.WhenAll(commits))
                    .Where(raced => raced.Outcome.Match(_ => false, stale => true))
            )
                await memory.Entities<User>()
                    .Entity(own.UserId)
                    .Switch(_ => writtenWhileStale.Add(own.UserId), _ => { });
        }

        Assert.Empty(writtenWhileStale);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsOneCommitted_WhenBranchesRaceForTheLastSeat(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var commitCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var venue = Guid.NewGuid();
            var seedingBranch = memory.NewBranch();
            await seedingBranch.Save(
                new Post(Guid.NewGuid(), venue, $"round-{round} seat 1", 0, DateTime.UtcNow)
            );
            await seedingBranch.Save(
                new Post(Guid.NewGuid(), venue, $"round-{round} seat 2", 0, DateTime.UtcNow)
            );
            await seedingBranch.Commit();
            var racingMemorizing = Enumerable
                .Range(0, 8)
                .Select(_ =>
                    memory.NewBranch()
                ).ToList();
            foreach (var branch in racingMemorizing)
            {
                var postCount = await branch.Recall()
                    .Projection(
                        new PostCountQuery(venue)
                    );
                if (postCount < 3)
                    await branch.Save(
                        new Post(Guid.NewGuid(), venue, $"round-{round} seat 3", 0, DateTime.UtcNow)
                    );
            }
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racingMemorizing
                .Select(branch => Task.Run(async () =>
                {
                    await release.Task;
                    return await branch.Commit();
                })).ToList();
            release.SetResult();
            commitCounts.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(committed => true, _ => false))
            );
        }

        Assert.Equal(new[] { 1 }, commitCounts.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsOneCommitted_WhenBranchesRaceForTheLastSeatAWarpCounts(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var warpedMemory = new WarpedMemory(
            new EmptyWarps()
                .With(
                    new MemoryWideCountWarp(memory)
                ),
            memory
        );
        var commitCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var venue = Guid.NewGuid();
            var seedingBranch = memory.NewBranch();
            await seedingBranch.Save(
                new Post(Guid.NewGuid(), venue, $"round-{round} seat 1", 0, DateTime.UtcNow)
            );
            await seedingBranch.Save(
                new Post(Guid.NewGuid(), venue, $"round-{round} seat 2", 0, DateTime.UtcNow)
            );
            await seedingBranch.Commit();
            var racingMemorizing = Enumerable
                .Range(0, 8)
                .Select(_ =>
                    warpedMemory.NewBranch()
                ).ToList();
            foreach (var branch in racingMemorizing)
            {
                var postCount = await branch.Recall()
                    .Projection(
                        new PostCountQuery(venue)
                    );
                if (postCount < 3)
                    await branch.Save(
                        new Post(Guid.NewGuid(), venue, $"round-{round} seat 3", 0, DateTime.UtcNow)
                    );
            }
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racingMemorizing
                .Select(branch => Task.Run(async () =>
                {
                    await release.Task;
                    return await branch.Commit();
                })).ToList();
            release.SetResult();
            commitCounts.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(committed => true, _ => false))
            );
        }

        Assert.Equal(new[] { 1 }, commitCounts.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsEveryOneCommitted_WhenBranchesRaceToWriteTheSameEntitiesInOppositeOrders(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var commitCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, 5))
        {
            var users = Enumerable.Range(0, 40)
                .Select(number => new User(Guid.NewGuid(), $"user-{number} of round-{round}"))
                .ToList();
            var seedingBranch = memory.NewBranch();
            foreach (var user in users)
                await seedingBranch.Save(user);
            await seedingBranch.Commit();
            var racingMemorizing = Enumerable.Range(0, 2)
                .Select(_ =>
                    memory.NewBranch()
                ).ToList();
            foreach (var user in users)
                await racingMemorizing[0].Save(user);
            foreach (var user in Enumerable.Reverse(users))
                await racingMemorizing[1].Save(user);
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racingMemorizing
                .Select(branch => Task.Run(async () =>
                {
                    await release.Task;
                    return await branch.Commit();
                })).ToList();
            release.SetResult();
            commitCounts.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(committed => true, _ => false))
            );
        }

        Assert.Equal(new[] { 2 }, commitCounts.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsEveryOneCommitted_WhenBranchesRaceToDeleteTheManyEntitiesTheOtherSaves(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var commitCounts = new List<int>();
        var firstUsers = Enumerable.Range(0, 200)
            .Select(number => new User(Guid.NewGuid(), $"first-{number}"))
            .ToList();
        var secondUsers = Enumerable.Range(0, 200)
            .Select(number => new User(Guid.NewGuid(), $"second-{number}"))
            .ToList();
        foreach (var _ in Enumerable.Range(0, 3))
        {
            var seedingBranch = memory.NewBranch();
            foreach (var user in firstUsers.Concat(secondUsers))
                await seedingBranch.Save(user);
            await seedingBranch.Commit();
            var racingMemorizing = Enumerable.Range(0, 2)
                .Select(_ =>
                    memory.NewBranch()
                ).ToList();
            foreach (var user in firstUsers)
            {
                await racingMemorizing[0].Save(user);
                await racingMemorizing[1].Delete<User>(user.UserId);
            }
            foreach (var user in secondUsers)
            {
                await racingMemorizing[0].Delete<User>(user.UserId);
                await racingMemorizing[1].Save(user);
            }
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racingMemorizing
                .Select(branch => Task.Run(async () =>
                {
                    await release.Task;
                    return await branch.Commit();
                })).ToList();
            release.SetResult();
            commitCounts.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(committed => true, _ => false))
            );
        }

        Assert.Equal(new[] { 2 }, commitCounts.Distinct());
    }
}
