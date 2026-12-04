using Apia.Query;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>
/// What commits racing at the same instant end as: one committed where they compete for one entity,
/// and every one committed where they compete for nothing. Concurrent by nature: each case releases
/// its branches together, so that the comparison of one commit falls inside the window between
/// another's comparison and its write, and repeats enough rounds that a backend letting two commits
/// through, or refusing one that contradicts nothing, cannot stay green by luck.
/// </summary>
public sealed class RacingCommitTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsOneCommitted_WhenBranchesRaceToWriteOneEntity(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyOverrides());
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
        var memory = memories.Memory(new EmptyOverrides());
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
        var memory = memories.Memory(new EmptyOverrides());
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
}
