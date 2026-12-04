using Apia.File;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.File;

/// <summary>
/// The file backend's own promises, the ones the contract suite cannot drive because they need a write
/// that fails or a second memory over the same directory. A serialisation failure once emptied the
/// type's file before it ever wrote into it, and once left an earlier type of the same commit written
/// while a later one was not.
/// </summary>
public sealed class FileMemoryTests
{
    [Fact]
    public async Task Commit_Throws_WhenAnEntityCannotBeSerialised()
    {
        var memory = new FileMemory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
            new ExampleIdentities(),
            new EmptyOverrides());
        var branch = memory.Branches().Branch();
        await branch.Save(new Measurement(Guid.NewGuid(), double.NaN));

        await Assert.ThrowsAnyAsync<ArgumentException>(async () => await branch.Commit());
    }

    [Fact]
    public async Task Vault_Entity_ReturnsTheEarlierEntity_WhenALaterWriteFailed()
    {
        var memory = new FileMemory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
            new ExampleIdentities(),
            new EmptyOverrides());
        var measured = new Measurement(Guid.NewGuid(), 21.5);
        var earlier = memory.Branches().Branch();
        await earlier.Save(measured);
        await earlier.Commit();
        var later = memory.Branches().Branch();
        await later.Save(new Measurement(Guid.NewGuid(), double.NaN));
        try { await later.Commit(); } catch (ArgumentException) { }

        Assert.Equal(
            measured,
            (await memory.Recall().Vault<Measurement>().Entity(measured.MeasurementId))
                .Match(found => found, _ => throw new InvalidOperationException("NotFound")));
    }

    [Fact]
    public async Task Vault_Entity_ReturnsNotFound_WhenTheCommitFailedOnALaterEntityType()
    {
        var memory = new FileMemory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
            new ExampleIdentities(),
            new EmptyOverrides());
        var user = new User(Guid.NewGuid(), "Miro");
        var branch = memory.Branches().Branch();
        await branch.Save(user);
        await branch.Save(new Measurement(Guid.NewGuid(), double.NaN));
        try { await branch.Commit(); } catch (ArgumentException) { }

        Assert.True((await memory.Recall().Vault<User>().Entity(user.UserId)).Match(_ => false, _ => true));
    }

    [Fact]
    public async Task Commit_ReportsOneCommitted_WhenMemoriesOverOneDirectoryRaceToWriteOneEntity()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var user = new User(Guid.NewGuid(), "seeded");
        var seeding = new FileMemory(directory, new ExampleIdentities(), new EmptyOverrides()).Branches().Branch();
        await seeding.Save(user);
        await seeding.Commit();
        var committed = new List<int>();
        foreach (var round in Enumerable.Range(0, 10))
        {
            var racing = Enumerable.Range(0, 4)
                .Select(_ =>
                    new FileMemory(directory, new ExampleIdentities(), new EmptyOverrides())
                        .Branches()
                        .Branch())
                .ToList();
            foreach (var branch in racing)
            {
                await branch.Recall().Vault<User>().Entity(user.UserId);
                await branch.Save(user with { Username = $"round-{round}" });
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
}
