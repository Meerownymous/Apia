using System.Text;
using Apia.Blobs;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Query;
using Apia.Ram;
using Apia.Scope;
using Apia.Tests.Backend;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>The promises a use case relies on for blobs, run through the memory on every backend; an unreachable backend shows as skipped.</summary>
public sealed class BlobTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_StreamsTheSavedBytes_WhenCommitted(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var raw = Enumerable.Range(0, 300_000)
            .Select(index => (byte)(index * 7 % 251))
            .ToArray();
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream(raw)
                )
            )
        );
        await branch.Commit();
        var blob = await memory.Entity<AsBlob<Poster>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var read = await blob.Stream();
        using var copy = new MemoryStream();
        await read.CopyToAsync(copy);

        Assert.Equal(raw, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_StreamsNoBytes_WhenEmptyRawDataWasCommitted(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Blank"),
                new GivenContent(new MemoryStream())
            )
        );
        await branch.Commit();
        var blob = await memory.Entity<AsBlob<Poster>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var read = await blob.Stream();
        using var copy = new MemoryStream();
        await read.CopyToAsync(copy);

        Assert.Empty(copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_GivesTheSavedDetails_WhenCommitted(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        await branch.Commit();

        Assert.Equal(
            new Poster("Night"),
            await memory.Entity<AsBlob<Poster>>(id)
                .Match(found => found.Details(), _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_StreamsTheLaterBytes_WhenSavedTwice(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var first = memory.Branches()
            .Branch();
        await first.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        await first.Commit();
        var second = memory.Branches()
            .Branch();
        await second.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([4, 5])
                )
            )
        );
        await second.Commit();
        var blob = await memory.Entity<AsBlob<Poster>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var read = await blob.Stream();
        using var copy = new MemoryStream();
        await read.CopyToAsync(copy);

        Assert.Equal(new byte[] { 4, 5 }, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_StreamsItsOwnBytes_WhenTwoBlobTypesShareAnId(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1, 2])
                )
            )
        );
        await branch.Save(
            new AsBlob<Scan>(
                id,
                new Scan(Guid.NewGuid()),
                new GivenContent(
                    new MemoryStream([3])
                )
            )
        );
        await branch.Commit();
        var blob = await memory.Entity<AsBlob<Poster>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var read = await blob.Stream();
        using var copy = new MemoryStream();
        await read.CopyToAsync(copy);

        Assert.Equal(new byte[] { 1, 2 }, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task BranchRecall_Entity_StreamsTheStagedBytes_BeforeTheCommit(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([9, 8, 7])
                )
            )
        );
        var blob = await branch.Entity<AsBlob<Poster>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var read = await blob.Stream();
        using var copy = new MemoryStream();
        await read.CopyToAsync(copy);

        Assert.Equal(new byte[] { 9, 8, 7 }, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_All_StreamsEveryCommittedBlob(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                Guid.NewGuid(),
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await branch.Save(
            new AsBlob<Poster>(
                Guid.NewGuid(),
                new Poster("Day"),
                new GivenContent(
                    new MemoryStream([2])
                )
            )
        );
        await branch.Commit();

        Assert.Equal(
            2,
            (
                await memory.All<AsBlob<Poster>>()
                    .ToListAsync()
            ).Count
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_All_StreamsEachBlobItsOwnBytes_WhenOneCommitSavedHundreds(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var branch = memory.Branches()
            .Branch();
        foreach (var index in Enumerable.Range(0, 200))
            await branch.Save(
                new AsBlob<Poster>(
                    Guid.NewGuid(),
                    new Poster($"poster-{index}"),
                    new GivenContent(
                        new MemoryStream(
                            Encoding.UTF8.GetBytes($"poster-{index}")
                        )
                    )
                )
            );
        await branch.Commit();
        var matching = 0;
        await foreach (var blob in
            memory.All<AsBlob<Poster>>()
        )
        {
            using var reader = new StreamReader(
                await blob.Stream()
            );
            matching += await reader.ReadToEndAsync() == blob.Details().Title ? 1 : 0;
        }

        Assert.Equal(200, matching);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_ReturnsNotFound_WhenSavedAndNotCommitted(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await memory.Branches()
            .Branch()
            .Save(
                new AsBlob<Poster>(
                    id,
                    new Poster("Night"),
                    new GivenContent(
                        new MemoryStream([1, 2, 3])
                    )
                )
            );

        Assert.True(
            await memory.Entity<AsBlob<Poster>>(id)
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_ReturnsNotFound_WhenTheCommitWentStale(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(user);
        await seeding.Commit();
        var stale = memory.Branches()
            .Branch();
        await stale.Entity<User>(user.UserId);
        var overtaking = memory.Branches()
            .Branch();
        await overtaking.Save(user with { Username = "Ralph" });
        await overtaking.Commit();
        var id = Guid.NewGuid();
        await stale.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        await stale.Commit();

        Assert.True(
            await memory.Entity<AsBlob<Poster>>(id)
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_ReturnsNotFound_WhenTheCommitFailed(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var failing = memory.Branches()
            .Branch();
        await failing.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        await failing.Save(
            new Note(Guid.NewGuid(), "a type without an identity fails the commit")
        );
        await Record.ExceptionAsync(failing.Commit);

        Assert.True(
            await memory.Entity<AsBlob<Poster>>(id)
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Commit_IsStale_WhenABlobItReadChangedSince(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await seeding.Commit();
        var stale = memory.Branches()
            .Branch();
        await stale.Entity<AsBlob<Poster>>(id);
        var overtaking = memory.Branches()
            .Branch();
        await overtaking.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Day"),
                new GivenContent(
                    new MemoryStream([2])
                )
            )
        );
        await overtaking.Commit();
        await stale.Save(
            new Concert(Guid.NewGuid(), "Gig", id)
        );

        Assert.True(
            await stale.Commit()
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_FindsTheBlobAnEntityRefersTo_WhenBothWereCommittedTogether(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var concert = new Concert(Guid.NewGuid(), "Gig", Guid.NewGuid());
        var branch = memory.Branches()
            .Branch();
        await branch.Save(concert);
        await branch.Save(
            new AsBlob<Poster>(
                concert.PosterId,
                new Poster("Gig"),
                new GivenContent(
                    new MemoryStream([1, 2])
                )
            )
        );
        await branch.Commit();
        var poster = await memory.Entity<Concert>(concert.ConcertId)
            .Match(found => found.PosterId, _ => throw new InvalidOperationException("NotFound"));

        Assert.True(
            await memory.Entity<AsBlob<Poster>>(poster)
                .Match(_ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_FindsNeitherEntityNorBlob_WhenTheirCommitWentStale(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(user);
        await seeding.Commit();
        var stale = memory.Branches()
            .Branch();
        await stale.Entity<User>(user.UserId);
        var overtaking = memory.Branches()
            .Branch();
        await overtaking.Save(user with { Username = "Ralph" });
        await overtaking.Commit();
        var concert = new Concert(Guid.NewGuid(), "Gig", Guid.NewGuid());
        await stale.Save(concert);
        await stale.Save(
            new AsBlob<Poster>(
                concert.PosterId,
                new Poster("Gig"),
                new GivenContent(
                    new MemoryStream([1, 2])
                )
            )
        );
        await stale.Commit();
        var entity = await memory.Entity<Concert>(concert.ConcertId)
            .Match(_ => true, _ => false);
        var blob = await memory.Entity<AsBlob<Poster>>(concert.PosterId)
            .Match(_ => true, _ => false);

        Assert.Equal((false, false), (entity, blob));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Save_ReadsTheRawDataInBoundedChunks(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var asked = new List<int>();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                Guid.NewGuid(),
                new Poster("Night"),
                new GivenContent(
                    new RecordedStream(new byte[1_000_000], asked)
                )
            )
        );

        Assert.InRange(asked.Max(), 1, 81920);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public void Entities_Matching_IsRefused_OnABlobType(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());

        Assert.Throws<InvalidOperationException>(() =>
            memory.Matching<AsBlob<Poster>>(blob => blob.Details().Title == "Night")
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public void BranchRecall_Matching_IsRefused_OnABlobType(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());

        Assert.Throws<InvalidOperationException>(() =>
            memory.Branches()
                .Branch()
                .Matching<AsBlob<Poster>>(blob => blob.Details().Title == "Night")
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_FindsTheBlob_WhenTheEntityReferringToItWasDeleted(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var concert = new Concert(Guid.NewGuid(), "Gig", Guid.NewGuid());
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(concert);
        await seeding.Save(
            new AsBlob<Poster>(
                concert.PosterId,
                new Poster("Gig"),
                new GivenContent(
                    new MemoryStream([1, 2])
                )
            )
        );
        await seeding.Commit();
        var deleting = memory.Branches()
            .Branch();
        await deleting.Delete<Concert>(concert.ConcertId);
        await deleting.Commit();

        Assert.True(
            await memory.Entity<AsBlob<Poster>>(concert.PosterId)
                .Match(_ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_ReturnsNotFound_WhenTheBlobWasDeleted(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1, 2])
                )
            )
        );
        await seeding.Commit();
        var deleting = memory.Branches()
            .Branch();
        await deleting.Delete<AsBlob<Poster>>(id);
        await deleting.Commit();

        Assert.True(
            await memory.Entity<AsBlob<Poster>>(id)
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task ScopedRecall_Entity_ReturnsNotFound_ForABlobTheScopeOfItsTypeExcludes(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Scan>(
                id,
                new Scan(Guid.NewGuid()),
                new GivenContent(
                    new MemoryStream([1, 2])
                )
            )
        );
        await seeding.Commit();

        Assert.True(
            await new ScopedMemory<Guid>(
                memory,
                new EmptyWarps(),
                new EmptyScopes<Guid>()
                    .With(new ScanOwnerScope()),
                Guid.NewGuid()
            )
                .Entity<AsBlob<Scan>>(id)
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task ScopedRecall_Entity_FindsABlobOfATypeNoScopeCovers(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1, 2])
                )
            )
        );
        await seeding.Commit();

        Assert.True(
            await new ScopedMemory<Guid>(
                memory,
                new EmptyWarps(),
                new EmptyScopes<Guid>()
                    .With(new ScanOwnerScope()),
                Guid.NewGuid()
            )
                .Entity<AsBlob<Poster>>(id)
                .Match(_ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Commit_KeepsTheRawData_InTheContentsTheMemoryWasGiven(ITheoryMemories memories)
    {
        var written = new List<Guid>();
        var given = new RamContents();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RecordedContents(given, written, [])
        );
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                Guid.NewGuid(),
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([4, 5, 6])
                )
            )
        );
        await branch.Commit();
        await using var kept = await given.Content(written.Single());
        using var copy = new MemoryStream();
        await kept.CopyToAsync(copy);

        Assert.Equal([4, 5, 6], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Commit_RemovesTheRawDataOfEveryBlobItReplaced_WhenItReplacedMany(ITheoryMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var ids = Enumerable.Range(0, 20)
            .Select(_ => Guid.NewGuid())
            .ToList();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RecordedContents(new RamContents(), written, removed)
        );
        var saving = memory.Branches()
            .Branch();
        foreach (var id in ids)
            await saving.Save(
                new AsBlob<Poster>(
                    id,
                    new Poster("Night"),
                    new GivenContent(
                        new MemoryStream([1])
                    )
                )
            );
        await saving.Commit();
        var replacing = memory.Branches()
            .Branch();
        foreach (var id in ids)
            await replacing.Save(
                new AsBlob<Poster>(
                    id,
                    new Poster("Night"),
                    new GivenContent(
                        new MemoryStream([2])
                    )
                )
            );
        await replacing.Commit();

        Assert.Equal(
            written.Take(20)
                .Order(),
            removed.Order()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Commit_LeavesTheRawDataOfOneBlobAlone_WhenSeveralReplacedItAtOnce(ITheoryMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RecordedContents(new RamContents(), written, removed)
        );
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await seeding.Commit();
        var replacing = new List<IBranch>();
        for (var number = 0; number < 16; number++)
        {
            var branch = memory.Branches()
                .Branch();
            await branch.Save(
                new AsBlob<Poster>(
                    id,
                    new Poster("Day"),
                    new GivenContent(
                        new MemoryStream([2])
                    )
                )
            );
            replacing.Add(branch);
        }
        await Task.WhenAll(
            replacing.Select(branch => Task.Run(branch.Commit))
        );

        Assert.Single(
            written.Except(removed)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Commit_IsStale_WhenABlobItSavedWasReplacedSince(ITheoryMemories memories)
    {
        var memory = memories.Memory(
            new EmptyWarps()
        );
        var id = Guid.NewGuid();
        var late = memory.Branches()
            .Branch();
        await late.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        var overtaking = memory.Branches()
            .Branch();
        await overtaking.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([2])
                )
            )
        );
        await overtaking.Commit();

        Assert.True(
            await late.Commit()
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Commit_IsStale_WhenABlobItDeletedWasReplacedSince(ITheoryMemories memories)
    {
        var memory = memories.Memory(
            new EmptyWarps()
        );
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await seeding.Commit();
        var late = memory.Branches()
            .Branch();
        await late.Delete<AsBlob<Poster>>(id);
        var overtaking = memory.Branches()
            .Branch();
        await overtaking.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([2])
                )
            )
        );
        await overtaking.Commit();

        Assert.True(
            await late.Commit()
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_StreamsTheCommittedBytes_WhenABranchCommittedAfterItsSaveFailed(ITheoryMemories memories)
    {
        var memory = memories.Memory(
            new EmptyWarps()
        );
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        await seeding.Commit();
        var branch = memory.Branches()
            .Branch();
        await Record.ExceptionAsync(() =>
            branch.Save(
                new AsBlob<Poster>(
                    id,
                    new Poster("Day"),
                    new StoredContent(new RamContents(), Guid.NewGuid())
                )
            )
        );
        await branch.Commit();
        var blob = await memory.Entity<AsBlob<Poster>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var read = await blob.Stream();
        using var copy = new MemoryStream();
        await read.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_StreamsTheCommittedBytes_WhenTheAnswerOfTheCommitWasLost(ITheoryMemories memories)
    {
        var warps = new EmptyWarps();
        var memory = new BlobMemory<Poster>(
            new RamContents(),
            warps,
            new AnswerLosingMemory(
                memories.Memory(warps)
            )
        );
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        await Record.ExceptionAsync(branch.Commit);
        var blob = await memory.Entity<AsBlob<Poster>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var read = await blob.Stream();
        using var copy = new MemoryStream();
        await read.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Commit_RemovesTheStagedRawData_WhenTheCommitWentStale(ITheoryMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RecordedContents(new RamContents(), written, removed)
        );
        var user = new User(Guid.NewGuid(), "Ada");
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(user);
        await seeding.Commit();
        var stale = memory.Branches()
            .Branch();
        await stale.Entity<User>(user.UserId);
        var overtaking = memory.Branches()
            .Branch();
        await overtaking.Save(user with { Username = "Ralph" });
        await overtaking.Commit();
        await stale.Save(
            new AsBlob<Poster>(
                Guid.NewGuid(),
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        await stale.Commit();

        Assert.Equal(written, removed);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Commit_RemovesTheStagedRawData_WhenTheCommitFailed(ITheoryMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RecordedContents(new RamContents(), written, removed)
        );
        var failing = memory.Branches()
            .Branch();
        await failing.Save(
            new AsBlob<Poster>(
                Guid.NewGuid(),
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        await failing.Save(
            new Note(Guid.NewGuid(), "a type without an identity fails the commit")
        );
        await Record.ExceptionAsync(failing.Commit);

        Assert.Equal(written, removed);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Commit_RemovesTheReplacedRawData_WhenACommittedBlobIsSavedAgain(ITheoryMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RecordedContents(new RamContents(), written, removed)
        );
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await seeding.Commit();
        var replacing = memory.Branches()
            .Branch();
        await replacing.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Day"),
                new GivenContent(
                    new MemoryStream([2])
                )
            )
        );
        await replacing.Commit();

        Assert.Equal([written[0]], removed);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Commit_RemovesTheRawData_WhenTheBlobIsDeleted(ITheoryMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RecordedContents(new RamContents(), written, removed)
        );
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await seeding.Commit();
        var deleting = memory.Branches()
            .Branch();
        await deleting.Delete<AsBlob<Poster>>(id);
        await deleting.Commit();

        Assert.Equal(written, removed);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Commit_RemovesTheEarlierRawData_WhenItsBranchSavedTheBlobTwice(ITheoryMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RecordedContents(new RamContents(), written, removed)
        );
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await branch.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Day"),
                new GivenContent(
                    new MemoryStream([2])
                )
            )
        );
        await branch.Commit();

        Assert.Equal([written[0]], removed);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Commit_RemovesTheRawData_WhenItsBranchSavedAndDeletedTheBlob(ITheoryMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RecordedContents(new RamContents(), written, removed)
        );
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await branch.Delete<AsBlob<Poster>>(id);
        await branch.Commit();

        Assert.Equal(written, removed);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Commit_LeavesTheCommittedRawData_WhenTheCommitWentStale(ITheoryMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RecordedContents(new RamContents(), written, removed)
        );
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await seeding.Commit();
        var stale = memory.Branches()
            .Branch();
        await stale.Entity<AsBlob<Poster>>(id);
        await stale.Delete<AsBlob<Poster>>(id);
        var overtaking = memory.Branches()
            .Branch();
        await overtaking.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Day"),
                new GivenContent(
                    new MemoryStream([2])
                )
            )
        );
        await overtaking.Commit();
        await stale.Commit();

        Assert.Equal([written[0]], removed);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Commit_NamesTheBlob_AmongWhatItWrote(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );

        Assert.Equal(
            [
                new Changed(typeof(AsBlob<Poster>), id)
            ],
            await branch.Commit()
                .Match(committed => committed.Changes, stale => stale.Changes)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Commit_NamesTheBlob_ItsReadHasMovedOf(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await seeding.Commit();
        var stale = memory.Branches()
            .Branch();
        await stale.Entity<AsBlob<Poster>>(id);
        await stale.Save(
            new Concert(Guid.NewGuid(), "Gig", id)
        );
        var overtaking = memory.Branches()
            .Branch();
        await overtaking.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Day"),
                new GivenContent(
                    new MemoryStream([2])
                )
            )
        );
        await overtaking.Commit();

        Assert.Equal(
            [
                new Changed(typeof(AsBlob<Poster>), id)
            ],
            await stale.Commit()
                .Match(_ => [], outcome => outcome.Changes)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Projection_FindsBlobsOfEveryType_ThroughTheRecallItIsHanded(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await branch.Save(
            new AsBlob<Scan>(
                id,
                new Scan(Guid.NewGuid()),
                new GivenContent(
                    new MemoryStream([2])
                )
            )
        );
        await branch.Commit();

        Assert.True(
            await memory.Projection(
                new AsProjectionQuery<bool>(async recall =>
                    await recall.Entity<AsBlob<Poster>>(id)
                        .Match(_ => true, _ => false)
                    && await recall.Entity<AsBlob<Scan>>(id)
                        .Match(_ => true, _ => false)
                )
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task BranchProjection_FindsABlob_BeforeTheCommit(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );

        Assert.True(
            await branch.Projection(
                new AsProjectionQuery<bool>(async recall =>
                    await recall.Entity<AsBlob<Poster>>(id)
                        .Match(_ => true, _ => false)
                )
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_StreamsTheCommittedBytes_WhenTidyingUpAfterTheCommitFailed(ITheoryMemories memories)
    {
        var memory = memories.Memory(
            new EmptyWarps(),
            new FirstRemovalFailingContents(
                new RamContents()
            )
        );
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Scan>(
                id,
                new Scan(Guid.NewGuid()),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        // A second save leaves the first one's raw data to remove once the commit has gone through.
        await branch.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([4])
                )
            )
        );
        await branch.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Day"),
                new GivenContent(
                    new MemoryStream([5])
                )
            )
        );
        await Record.ExceptionAsync(branch.Commit);
        var blob = await memory.Entity<AsBlob<Scan>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var read = await blob.Stream();
        using var copy = new MemoryStream();
        await read.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Commit_IsCommitted_WhenTidyingUpAfterItFailed(ITheoryMemories memories)
    {
        var memory = memories.Memory(
            new EmptyWarps(),
            new FirstRemovalFailingContents(
                new RamContents()
            )
        );
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Scan>(
                id,
                new Scan(Guid.NewGuid()),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        // A second save leaves the first one's raw data to remove once the commit has gone through.
        await branch.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream([4])
                )
            )
        );
        await branch.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Day"),
                new GivenContent(
                    new MemoryStream([5])
                )
            )
        );

        Assert.True(
            await branch.Commit()
                .Match(_ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_ReadsTheRawDataNoFurtherThanItsCaller(ITheoryMemories memories)
    {
        var asked = new List<int>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new MeteredContents(new RamContents(), asked)
        );
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                id,
                new Poster("Night"),
                new GivenContent(
                    new MemoryStream(new byte[1_000_000])
                )
            )
        );
        await branch.Commit();
        var blob = await memory.Entity<AsBlob<Poster>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var read = await blob.Stream();
        await read.ReadExactlyAsync(new byte[16]);

        Assert.InRange(asked.Sum(), 16, 81920);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task ScopeBranch_Save_Throws_ForABlobTheScopeOfItsTypeForbidsWriting(ITheoryMemories memories)
    {
        var branch =
            new ScopedMemory<Guid>(
                memories.Memory(new EmptyWarps()),
                new EmptyWarps(),
                new EmptyScopes<Guid>()
                    .With(new ScanOwnerScope()),
                Guid.NewGuid()
            )
                .Branches()
                .Branch();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await branch.Save(
                new AsBlob<Scan>(
                    Guid.NewGuid(),
                    new Scan(Guid.NewGuid()),
                    new GivenContent(
                        new MemoryStream([1, 2])
                    )
                )
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task ScopeBranch_Delete_Throws_ForABlobTheScopeOfItsTypeForbidsDeleting(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Scan>(
                id,
                new Scan(Guid.NewGuid()),
                new GivenContent(
                    new MemoryStream([1, 2])
                )
            )
        );
        await seeding.Commit();
        var branch =
            new ScopedMemory<Guid>(
                memory,
                new EmptyWarps(),
                new EmptyScopes<Guid>()
                    .With(new ScanOwnerScope()),
                Guid.NewGuid()
            )
                .Branches()
                .Branch();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () => await branch.Delete<AsBlob<Scan>>(id));
    }
}
