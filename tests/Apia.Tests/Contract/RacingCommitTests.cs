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
        var committed = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var user = new User(Guid.NewGuid(), $"round-{round}");
            var seeding = memory.Branches()
                .Branch();
            await seeding.Save(user);
            await seeding.Commit();
            var racing = Enumerable.Range(0, 8)
                .Select(_ =>
                    memory.Branches()
                        .Branch()
                )
                .ToList();
            foreach (var branch in racing)
            {
                await branch.Entity<User>(user.UserId);
                await branch.Save(user with { Username = "racer" });
            }
            var released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racing
                .Select(branch => Task.Run(async () =>
                {
                    await released.Task;
                    return await branch.Commit();
                }))
                .ToList();
            released.SetResult();
            committed.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(_ => true, _ => false))
            );
        }

        Assert.Equal(new[] { 1 }, committed.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsOneCommitted_WhenBranchesRaceToCreateOneId(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var committed = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var user = new User(Guid.NewGuid(), $"round-{round}");
            var racing = Enumerable.Range(0, 8)
                .Select(_ =>
                    memory.Branches()
                        .Branch()
                )
                .ToList();
            foreach (var branch in racing)
            {
                await branch.Entity<User>(user.UserId);
                await branch.Save(user);
            }
            var released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racing
                .Select(branch => Task.Run(async () =>
                {
                    await released.Task;
                    return await branch.Commit();
                }))
                .ToList();
            released.SetResult();
            committed.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(_ => true, _ => false))
            );
        }

        Assert.Equal(new[] { 1 }, committed.Distinct());
    }
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsEveryOneCommitted_WhenBranchesRaceToWriteDistinctEntities(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var committed = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var racing = Enumerable.Range(0, 8)
                .Select(_ =>
                    memory.Branches()
                        .Branch()
                )
                .ToList();
            foreach (var branch in racing)
                await branch.Save(
                    new User(Guid.NewGuid(), $"round-{round}")
                );
            var released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racing
                .Select(branch => Task.Run(async () =>
                {
                    await released.Task;
                    return await branch.Commit();
                }))
                .ToList();
            released.SetResult();
            committed.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(_ => true, _ => false))
            );
        }

        Assert.Equal(new[] { 8 }, committed.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsEveryOneCommitted_WhenBranchesRaceToCreateDistinctIdsTheyReadAsAbsent(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var committed = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var racing = Enumerable.Range(0, 8)
                .Select(_ =>
                    memory.Branches()
                        .Branch()
                )
                .ToList();
            foreach (var branch in racing)
            {
                var user = new User(Guid.NewGuid(), $"round-{round}");
                await branch.Entity<User>(user.UserId);
                await branch.Save(user);
            }
            var released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racing
                .Select(branch => Task.Run(async () =>
                {
                    await released.Task;
                    return await branch.Commit();
                }))
                .ToList();
            released.SetResult();
            committed.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(_ => true, _ => false))
            );
        }

        Assert.Equal(new[] { 8 }, committed.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsEveryOneCommitted_WhenBranchesRaceToUpdateDistinctEntitiesTheyRead(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var committed = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var users = Enumerable.Range(0, 8)
                .Select(_ => new User(Guid.NewGuid(), $"round-{round}"))
                .ToList();
            var seeding = memory.Branches()
                .Branch();
            foreach (var user in users)
                await seeding.Save(user);
            await seeding.Commit();
            var racing = users.Select(user => (Branch: memory.Branches()
                .Branch(), User: user
            ))
                .ToList();
            foreach (var (branch, user) in racing)
            {
                await branch.Entity<User>(user.UserId);
                await branch.Save(user with { Username = "racer" });
            }
            var released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racing
                .Select(racer => Task.Run(async () =>
                {
                    await released.Task;
                    return await racer.Branch.Commit();
                }))
                .ToList();
            released.SetResult();
            committed.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(_ => true, _ => false))
            );
        }

        Assert.Equal(new[] { 8 }, committed.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsOneCommitted_WhenBranchesEachWriteWhatTheOtherRead(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var committed = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var first = new User(Guid.NewGuid(), $"round-{round}");
            var second = new User(Guid.NewGuid(), $"round-{round}");
            var seeding = memory.Branches()
                .Branch();
            await seeding.Save(first);
            await seeding.Save(second);
            await seeding.Commit();
            var readingFirst = memory.Branches()
                .Branch();
            await readingFirst.Entity<User>(first.UserId);
            await readingFirst.Save(second with { Username = "skewed" });
            var readingSecond = memory.Branches()
                .Branch();
            await readingSecond.Entity<User>(second.UserId);
            await readingSecond.Save(first with { Username = "skewed" });
            var released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = new[] { readingFirst, readingSecond }
                .Select(branch => Task.Run(async () =>
                {
                    await released.Task;
                    return await branch.Commit();
                }))
                .ToList();
            released.SetResult();
            committed.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(_ => true, _ => false))
            );
        }

        Assert.Equal(new[] { 1 }, committed.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_WritesNothing_WhenItReportsStale(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var writtenWhileStale = new List<Guid>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var contested = new User(Guid.NewGuid(), $"round-{round}");
            var seeding = memory.Branches()
                .Branch();
            await seeding.Save(contested);
            await seeding.Commit();
            // Half of the branches also race for one entity, so that some of them come back stale for a reason.
            var racing = Enumerable.Range(0, 8)
                .Select(index => (
                    Branch: memory.Branches()
                        .Branch(),
                    Own: new User(Guid.NewGuid(), "own"),
                    Contesting: index % 2 == 0
                ))
                .ToList();
            foreach (var (branch, own, contesting) in racing)
            {
                await branch.Entity<User>(own.UserId);
                await branch.Save(own);
                if (!contesting)
                    continue;
                await branch.Entity<User>(contested.UserId);
                await branch.Save(contested with { Username = "racer" });
            }
            var released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racing
                .Select(racer => Task.Run(async () =>
                {
                    await released.Task;
                    return (racer.Own, Outcome: await racer.Branch.Commit());
                }))
                .ToList();
            released.SetResult();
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
        var committed = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var venue = Guid.NewGuid();
            var seeding = memory.Branches()
                .Branch();
            await seeding.Save(
                new Post(Guid.NewGuid(), venue, $"round-{round} seat 1", 0, DateTime.UtcNow)
            );
            await seeding.Save(
                new Post(Guid.NewGuid(), venue, $"round-{round} seat 2", 0, DateTime.UtcNow)
            );
            await seeding.Commit();
            var racing = Enumerable
                .Range(0, 8)
                .Select(_ =>
                    memory.Branches()
                        .Branch()
                )
                .ToList();
            foreach (var branch in racing)
            {
                var seated = await branch.Projection(
                    new PostCountQuery(venue)
                );
                if (seated < 3)
                    await branch.Save(
                        new Post(Guid.NewGuid(), venue, $"round-{round} seat 3", 0, DateTime.UtcNow)
                    );
            }
            var released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racing
                .Select(branch => Task.Run(async () =>
                {
                    await released.Task;
                    return await branch.Commit();
                }))
                .ToList();
            released.SetResult();
            committed.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(_ => true, _ => false))
            );
        }

        Assert.Equal(new[] { 1 }, committed.Distinct());
    }
}
