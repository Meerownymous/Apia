using Apia.Memory;
using Apia.Query;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>
/// Commits racing at one instant: one commits per contested entity or answer, all commit where their entities are
/// disjoint, and a stale one writes nothing.
/// </summary>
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
            var seedingBranch = memory.Branches()
                .Branch();
            await seedingBranch.Save(user);
            await seedingBranch.Commit();
            var racingBranches = Enumerable.Range(0, 8)
                .Select(_ =>
                    memory.Branches()
                        .Branch()
                )
                .ToList();
            foreach (var branch in racingBranches)
            {
                await branch.Entity<User>(user.UserId);
                await branch.Save(user with { Username = "racer" });
            }
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racingBranches
                .Select(branch => Task.Run(async () =>
                {
                    await release.Task;
                    return await branch.Commit();
                }))
                .ToList();
            release.SetResult();
            commitCounts.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(_ => true, _ => false))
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
            var racingBranches = Enumerable.Range(0, 8)
                .Select(_ =>
                    memory.Branches()
                        .Branch()
                )
                .ToList();
            foreach (var branch in racingBranches)
            {
                await branch.Entity<User>(user.UserId);
                await branch.Save(user);
            }
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racingBranches
                .Select(branch => Task.Run(async () =>
                {
                    await release.Task;
                    return await branch.Commit();
                }))
                .ToList();
            release.SetResult();
            commitCounts.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(_ => true, _ => false))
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
            var racingBranches = Enumerable.Range(0, 8)
                .Select(_ =>
                    memory.Branches()
                        .Branch()
                )
                .ToList();
            foreach (var branch in racingBranches)
                await branch.Save(
                    new User(Guid.NewGuid(), $"round-{round}")
                );
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racingBranches
                .Select(branch => Task.Run(async () =>
                {
                    await release.Task;
                    return await branch.Commit();
                }))
                .ToList();
            release.SetResult();
            commitCounts.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(_ => true, _ => false))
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
            var racingBranches = Enumerable.Range(0, 8)
                .Select(_ =>
                    memory.Branches()
                        .Branch()
                )
                .ToList();
            foreach (var branch in racingBranches)
            {
                var user = new User(Guid.NewGuid(), $"round-{round}");
                await branch.Entity<User>(user.UserId);
                await branch.Save(user);
            }
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racingBranches
                .Select(branch => Task.Run(async () =>
                {
                    await release.Task;
                    return await branch.Commit();
                }))
                .ToList();
            release.SetResult();
            commitCounts.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(_ => true, _ => false))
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
            var seedingBranch = memory.Branches()
                .Branch();
            foreach (var user in users)
                await seedingBranch.Save(user);
            await seedingBranch.Commit();
            var racingBranches = users.Select(user => (Branch: memory.Branches()
                .Branch(), User: user
            ))
                .ToList();
            foreach (var (branch, user) in racingBranches)
            {
                await branch.Entity<User>(user.UserId);
                await branch.Save(user with { Username = "racer" });
            }
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racingBranches
                .Select(racer => Task.Run(async () =>
                {
                    await release.Task;
                    return await racer.Branch.Commit();
                }))
                .ToList();
            release.SetResult();
            commitCounts.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(_ => true, _ => false))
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
            var seedingBranch = memory.Branches()
                .Branch();
            await seedingBranch.Save(firstUser);
            await seedingBranch.Save(secondUser);
            await seedingBranch.Commit();
            var readingFirst = memory.Branches()
                .Branch();
            await readingFirst.Entity<User>(firstUser.UserId);
            await readingFirst.Save(secondUser with { Username = "skewed" });
            var readingSecond = memory.Branches()
                .Branch();
            await readingSecond.Entity<User>(secondUser.UserId);
            await readingSecond.Save(firstUser with { Username = "skewed" });
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = new[] { readingFirst, readingSecond }
                .Select(branch => Task.Run(async () =>
                {
                    await release.Task;
                    return await branch.Commit();
                }))
                .ToList();
            release.SetResult();
            commitCounts.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(_ => true, _ => false))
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
            var seedingBranch = memory.Branches()
                .Branch();
            await seedingBranch.Save(contestedUser);
            await seedingBranch.Commit();
            // Half of the branches also race for one entity, so that some of them come back stale for a reason.
            var racingBranches = Enumerable.Range(0, 8)
                .Select(index => (
                    Branch: memory.Branches()
                        .Branch(),
                    Own: new User(Guid.NewGuid(), "own"),
                    Contesting: index % 2 == 0
                ))
                .ToList();
            foreach (var (branch, own, contesting) in racingBranches)
            {
                await branch.Entity<User>(own.UserId);
                await branch.Save(own);
                if (!contesting)
                    continue;
                await branch.Entity<User>(contestedUser.UserId);
                await branch.Save(contestedUser with { Username = "racer" });
            }
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racingBranches
                .Select(racer => Task.Run(async () =>
                {
                    await release.Task;
                    return (racer.Own, Outcome: await racer.Branch.Commit());
                }))
                .ToList();
            release.SetResult();
            foreach (var (own, _) in
                (await Task.WhenAll(commits))
                    .Where(raced => raced.Outcome.Match(_ => false, _ => true))
            )
                await memory.Entity<User>(own.UserId)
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
            var seedingBranch = memory.Branches()
                .Branch();
            await seedingBranch.Save(
                new Post(Guid.NewGuid(), venue, $"round-{round} seat 1", 0, DateTime.UtcNow)
            );
            await seedingBranch.Save(
                new Post(Guid.NewGuid(), venue, $"round-{round} seat 2", 0, DateTime.UtcNow)
            );
            await seedingBranch.Commit();
            var racingBranches = Enumerable
                .Range(0, 8)
                .Select(_ =>
                    memory.Branches()
                        .Branch()
                )
                .ToList();
            foreach (var branch in racingBranches)
            {
                var postCount = await branch.Projection(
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
            var commits = racingBranches
                .Select(branch => Task.Run(async () =>
                {
                    await release.Task;
                    return await branch.Commit();
                }))
                .ToList();
            release.SetResult();
            commitCounts.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(_ => true, _ => false))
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
                    new StoreWidePostCountWarp(memory)
                ),
            memory
        );
        var commitCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var venue = Guid.NewGuid();
            var seedingBranch = memory.Branches()
                .Branch();
            await seedingBranch.Save(
                new Post(Guid.NewGuid(), venue, $"round-{round} seat 1", 0, DateTime.UtcNow)
            );
            await seedingBranch.Save(
                new Post(Guid.NewGuid(), venue, $"round-{round} seat 2", 0, DateTime.UtcNow)
            );
            await seedingBranch.Commit();
            var racingBranches = Enumerable
                .Range(0, 8)
                .Select(_ =>
                    warpedMemory.Branches()
                        .Branch()
                )
                .ToList();
            foreach (var branch in racingBranches)
            {
                var postCount = await branch.Projection(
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
            var commits = racingBranches
                .Select(branch => Task.Run(async () =>
                {
                    await release.Task;
                    return await branch.Commit();
                }))
                .ToList();
            release.SetResult();
            commitCounts.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(_ => true, _ => false))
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
            var seedingBranch = memory.Branches()
                .Branch();
            foreach (var user in users)
                await seedingBranch.Save(user);
            await seedingBranch.Commit();
            var racingBranches = Enumerable.Range(0, 2)
                .Select(_ =>
                    memory.Branches()
                        .Branch()
                )
                .ToList();
            foreach (var user in users)
                await racingBranches[0].Save(user);
            foreach (var user in Enumerable.Reverse(users))
                await racingBranches[1].Save(user);
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racingBranches
                .Select(branch => Task.Run(async () =>
                {
                    await release.Task;
                    return await branch.Commit();
                }))
                .ToList();
            release.SetResult();
            commitCounts.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(_ => true, _ => false))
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
            var seedingBranch = memory.Branches()
                .Branch();
            foreach (var user in firstUsers.Concat(secondUsers))
                await seedingBranch.Save(user);
            await seedingBranch.Commit();
            var racingBranches = Enumerable.Range(0, 2)
                .Select(_ =>
                    memory.Branches()
                        .Branch()
                )
                .ToList();
            foreach (var user in firstUsers)
            {
                await racingBranches[0].Save(user);
                await racingBranches[1].Delete<User>(user.UserId);
            }
            foreach (var user in secondUsers)
            {
                await racingBranches[0].Delete<User>(user.UserId);
                await racingBranches[1].Save(user);
            }
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racingBranches
                .Select(branch => Task.Run(async () =>
                {
                    await release.Task;
                    return await branch.Commit();
                }))
                .ToList();
            release.SetResult();
            commitCounts.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(_ => true, _ => false))
            );
        }

        Assert.Equal(new[] { 2 }, commitCounts.Distinct());
    }
}
