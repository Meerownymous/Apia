using Apia.Query;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>Commits racing at one instant: one commits per contested entity or answer, and all commit where what they read and write is disjoint.</summary>
public sealed class RacingCommitTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsOneCommitted_WhenBranchesRaceToWriteOneEntity(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var committed = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var user = new User(Guid.NewGuid(), $"round-{round}");
            var seeding = memory.Branches().Branch();
            await seeding.Save(user);
            await seeding.Commit();
            var racing = Enumerable.Range(0, 8).Select(_ => memory.Branches().Branch()).ToList();
            foreach (var branch in racing)
            {
                await branch.Recall().Vault<User>().Entity(user.UserId);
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
                (await Task.WhenAll(commits)).Count(outcome => outcome.Match(_ => true, _ => false)));
        }

        Assert.Equal(new[] { 1 }, committed.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsOneCommitted_WhenBranchesRaceToCreateOneId(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var committed = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var user = new User(Guid.NewGuid(), $"round-{round}");
            var racing = Enumerable.Range(0, 8).Select(_ => memory.Branches().Branch()).ToList();
            foreach (var branch in racing)
            {
                await branch.Recall().Vault<User>().Entity(user.UserId);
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
                (await Task.WhenAll(commits)).Count(outcome => outcome.Match(_ => true, _ => false)));
        }

        Assert.Equal(new[] { 1 }, committed.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsEveryOneCommitted_WhenBranchesRaceToWriteDistinctEntities(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var committed = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var racing = Enumerable.Range(0, 8).Select(_ => memory.Branches().Branch()).ToList();
            foreach (var branch in racing)
                await branch.Save(new User(Guid.NewGuid(), $"round-{round}"));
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
                (await Task.WhenAll(commits)).Count(outcome => outcome.Match(_ => true, _ => false)));
        }

        Assert.Equal(new[] { 8 }, committed.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsEveryOneCommitted_WhenBranchesReadDistinctEntitiesOfOneTypeByIdAndRace(
        ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var committed = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var users = Enumerable.Range(0, 8).Select(index => new User(Guid.NewGuid(), $"round-{round}-{index}")).ToList();
            var seeding = memory.Branches().Branch();
            foreach (var user in users)
                await seeding.Save(user);
            await seeding.Commit();
            var racing = users.Select(user => (User: user, Branch: memory.Branches().Branch())).ToList();
            foreach (var (user, branch) in racing)
            {
                await branch.Recall().Vault<User>().Entity(user.UserId);
                await branch.Save(user with { Username = "renamed" });
            }
            var released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racing
                .Select(raced => Task.Run(async () =>
                {
                    await released.Task;
                    return await raced.Branch.Commit();
                }))
                .ToList();
            released.SetResult();
            committed.Add(
                (await Task.WhenAll(commits)).Count(outcome => outcome.Match(_ => true, _ => false)));
        }

        Assert.Equal(new[] { 8 }, committed.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsOneCommitted_WhenBranchesRaceForTheLastSeat(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var committed = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var venue = Guid.NewGuid();
            var seeding = memory.Branches().Branch();
            await seeding.Save(new Post(Guid.NewGuid(), venue, $"round-{round} seat 1", 0, DateTime.UtcNow));
            await seeding.Save(new Post(Guid.NewGuid(), venue, $"round-{round} seat 2", 0, DateTime.UtcNow));
            await seeding.Commit();
            var racing = Enumerable.Range(0, 8).Select(_ => memory.Branches().Branch()).ToList();
            foreach (var branch in racing)
                if (await branch.Recall().Projection(new PostCount(venue)) < 3)
                    await branch.Save(new Post(Guid.NewGuid(), venue, $"round-{round} seat 3", 0, DateTime.UtcNow));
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
                (await Task.WhenAll(commits)).Count(outcome => outcome.Match(_ => true, _ => false)));
        }

        Assert.Equal(new[] { 1 }, committed.Distinct());
    }
}
