using System.Text;
using Apia.Memory.Blobs;
using Apia.Identity;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Query;
using Apia.Ram;
using Apia.Memory.Scope;
using Apia.Tests.Backend;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Scoping;
using Apia.Tests.Storing;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>What a memory of every backend promises about blobs.</summary>
public sealed class BlobTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_StreamsTheSavedBytes_WhenCommitted(IFreshMemories memories)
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
                new Poster(id, "Night"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_StreamsNoBytes_WhenEmptyRawDataWasCommitted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                new Poster(id, "Blank"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_GivesTheSavedDetails_WhenCommitted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        await branch.Commit();

        Assert.Equal(
            new Poster(id, "Night"),
            await memory.Entity<AsBlob<Poster>>(id)
                .Match(found => found.Details(), _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_StreamsTheLaterBytes_WhenSavedTwice(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var first = memory.Branches()
            .Branch();
        await first.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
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
                new Poster(id, "Night"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_StreamsItsOwnBytes_WhenTwoBlobTypesShareAnId(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1, 2])
                )
            )
        );
        await branch.Save(
            new AsBlob<Scan>(
                new Scan(id, Guid.NewGuid()),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task BranchRecall_Entity_StreamsTheStagedBytes_BeforeTheCommit(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_All_StreamsEveryCommittedBlob(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                new Poster(Guid.NewGuid(), "Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await branch.Save(
            new AsBlob<Poster>(
                new Poster(Guid.NewGuid(), "Day"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_All_StreamsEachBlobItsOwnBytes_WhenOneCommitSavedHundreds(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var branch = memory.Branches()
            .Branch();
        foreach (var index in Enumerable.Range(0, 200))
            await branch.Save(
                new AsBlob<Poster>(
                    new Poster(Guid.NewGuid(), $"poster-{index}"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_ReturnsNotFound_WhenSavedAndNotCommitted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await memory.Branches()
            .Branch()
            .Save(
                new AsBlob<Poster>(
                    new Poster(id, "Night"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_ReturnsNotFound_WhenTheCommitWentStale(IFreshMemories memories)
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
                new Poster(id, "Night"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_ReturnsNotFound_WhenTheCommitFailed(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps(), new WriteRefusingStore<Comment>());
        var id = Guid.NewGuid();
        var failing = memory.Branches()
            .Branch();
        await failing.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        await failing.Save(
            new Comment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "refused", DateTime.UnixEpoch)
        );
        await Record.ExceptionAsync(failing.Commit);

        Assert.True(
            await memory.Entity<AsBlob<Poster>>(id)
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_IsStale_WhenABlobItReadChangedSince(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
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
                new Poster(id, "Day"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_FindsTheBlobAnEntityRefersTo_WhenBothWereCommittedTogether(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var concert = new Concert(Guid.NewGuid(), "Gig", Guid.NewGuid());
        var branch = memory.Branches()
            .Branch();
        await branch.Save(concert);
        await branch.Save(
            new AsBlob<Poster>(
                new Poster(concert.PosterId, "Gig"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_FindsNeitherEntityNorBlob_WhenTheirCommitWentStale(IFreshMemories memories)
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
                new Poster(concert.PosterId, "Gig"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Save_ReadsTheRawDataInBoundedChunks(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var asked = new List<int>();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                new Poster(Guid.NewGuid(), "Night"),
                new GivenContent(
                    new ReadSizeNotingStream(new byte[1_000_000], asked)
                )
            )
        );

        Assert.InRange(asked.Max(), 1, 81920);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public void Entities_Matching_IsRefused_OnABlobType(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());

        Assert.Throws<InvalidOperationException>(() =>
            memory.Matching<AsBlob<Poster>>(blob => blob.Details().Title == "Night")
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public void BranchRecall_Matching_IsRefused_OnABlobType(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());

        Assert.Throws<InvalidOperationException>(() =>
            memory.Branches()
                .Branch()
                .Matching<AsBlob<Poster>>(blob => blob.Details().Title == "Night")
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_FindsTheBlob_WhenTheEntityReferringToItWasDeleted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var concert = new Concert(Guid.NewGuid(), "Gig", Guid.NewGuid());
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(concert);
        await seeding.Save(
            new AsBlob<Poster>(
                new Poster(concert.PosterId, "Gig"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_ReturnsNotFound_WhenTheBlobWasDeleted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task ScopedRecall_Entity_ReturnsNotFound_ForABlobTheScopeOfItsTypeExcludes(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Scan>(
                new Scan(id, Guid.NewGuid()),
                new GivenContent(
                    new MemoryStream([1, 2])
                )
            )
        );
        await seeding.Commit();

        Assert.True(
            await new ScopedMemory(
                memory,
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new ScanOwnerScope(Guid.NewGuid())
                    )
            )
                .Entity<AsBlob<Scan>>(id)
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task ScopedRecall_Entity_FindsABlobOfATypeNoScopeCovers(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1, 2])
                )
            )
        );
        await seeding.Commit();

        Assert.True(
            await new ScopedMemory(
                memory,
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new ScanOwnerScope(Guid.NewGuid())
                    )
            )
                .Entity<AsBlob<Poster>>(id)
                .Match(_ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_KeepsTheRawData_InTheContentsTheMemoryWasGiven(IFreshMemories memories)
    {
        var written = new List<Guid>();
        var given = new RamContents();
        var memory = memories.Memory(
            new EmptyWarps(),
            new WriteAndRemovalNotingContents(given, written, [])
        );
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                new Poster(Guid.NewGuid(), "Night"),
                new GivenContent(
                    new MemoryStream([4, 5, 6])
                )
            )
        );
        await branch.Commit();
        await using var kept = await given.Stream(written.Single());
        using var copy = new MemoryStream();
        await kept.CopyToAsync(copy);

        Assert.Equal([4, 5, 6], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_RemovesTheRawDataOfEveryBlobItReplaced_WhenItReplacedMany(IFreshMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var ids = Enumerable.Range(0, 20)
            .Select(_ => Guid.NewGuid())
            .ToList();
        var memory = memories.Memory(
            new EmptyWarps(),
            new WriteAndRemovalNotingContents(new RamContents(), written, removed)
        );
        var saving = memory.Branches()
            .Branch();
        foreach (var id in ids)
            await saving.Save(
                new AsBlob<Poster>(
                    new Poster(id, "Night"),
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
                    new Poster(id, "Night"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_LeavesTheRawDataOfOneBlobAlone_WhenSeveralReplacedItAtOnce(IFreshMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new WriteAndRemovalNotingContents(new RamContents(), written, removed)
        );
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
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
                    new Poster(id, "Day"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_IsStale_WhenABlobItSavedWasReplacedSince(IFreshMemories memories)
    {
        var memory = memories.Memory(
            new EmptyWarps()
        );
        var id = Guid.NewGuid();
        var late = memory.Branches()
            .Branch();
        await late.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        var overtaking = memory.Branches()
            .Branch();
        await overtaking.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_IsStale_WhenABlobItDeletedWasReplacedSince(IFreshMemories memories)
    {
        var memory = memories.Memory(
            new EmptyWarps()
        );
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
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
                new Poster(id, "Night"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_StreamsTheCommittedBytes_WhenABranchCommittedAfterItsSaveFailed(IFreshMemories memories)
    {
        var memory = memories.Memory(
            new EmptyWarps()
        );
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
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
                    new Poster(id, "Day"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_StreamsTheCommittedBytes_WhenTheAnswerOfTheCommitWasLost(IFreshMemories memories)
    {
        var memory = new BlobMemory<Poster>(
            new RamContents(),
            new AsIdentity<Poster>(poster => poster.PosterId),
            new AnswerLosingMemory(
                memories.Memory(
                    new EmptyWarps()
                )
            )
        );
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_RemovesTheStagedRawData_WhenTheCommitWentStale(IFreshMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new WriteAndRemovalNotingContents(new RamContents(), written, removed)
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
                new Poster(Guid.NewGuid(), "Night"),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        await stale.Commit();

        Assert.Equal(written, removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_RemovesTheStagedRawData_WhenTheCommitFailed(IFreshMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = new BlobMemory<Poster>(
            new WriteAndRemovalNotingContents(new RamContents(), written, removed),
            new AsIdentity<Poster>(poster => poster.PosterId),
            memories.Memory(new EmptyWarps(), new WriteRefusingStore<Comment>())
        );
        var failing = memory.Branches()
            .Branch();
        await failing.Save(
            new AsBlob<Poster>(
                new Poster(Guid.NewGuid(), "Night"),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        await failing.Save(
            new Comment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "refused", DateTime.UnixEpoch)
        );
        await Record.ExceptionAsync(failing.Commit);

        Assert.Equal(written, removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_RemovesTheReplacedRawData_WhenACommittedBlobIsSavedAgain(IFreshMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new WriteAndRemovalNotingContents(new RamContents(), written, removed)
        );
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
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
                new Poster(id, "Day"),
                new GivenContent(
                    new MemoryStream([2])
                )
            )
        );
        await replacing.Commit();

        Assert.Equal([written[0]], removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_RemovesTheRawData_WhenTheBlobIsDeleted(IFreshMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new WriteAndRemovalNotingContents(new RamContents(), written, removed)
        );
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_RemovesTheEarlierRawData_WhenItsBranchSavedTheBlobTwice(IFreshMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new WriteAndRemovalNotingContents(new RamContents(), written, removed)
        );
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await branch.Save(
            new AsBlob<Poster>(
                new Poster(id, "Day"),
                new GivenContent(
                    new MemoryStream([2])
                )
            )
        );
        await branch.Commit();

        Assert.Equal([written[0]], removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_RemovesTheRawData_WhenItsBranchSavedAndDeletedTheBlob(IFreshMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new WriteAndRemovalNotingContents(new RamContents(), written, removed)
        );
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_LeavesTheCommittedRawData_WhenTheCommitWentStale(IFreshMemories memories)
    {
        var written = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new WriteAndRemovalNotingContents(new RamContents(), written, removed)
        );
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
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
                new Poster(id, "Day"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_NamesTheBlob_AmongWhatItWrote(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_NamesTheBlob_ItsReadHasMovedOf(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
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
                new Poster(id, "Day"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Projection_FindsBlobsOfEveryType_ThroughTheRecallItIsHanded(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await branch.Save(
            new AsBlob<Scan>(
                new Scan(id, Guid.NewGuid()),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task BranchProjection_FindsABlob_BeforeTheCommit(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_StreamsTheCommittedBytes_WhenRemovingRawDataAfterTheCommitFailed(IFreshMemories memories)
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
                new Scan(id, Guid.NewGuid()),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        // The second save replaces the raw data of the first, which the commit then removes.
        await branch.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([4])
                )
            )
        );
        await branch.Save(
            new AsBlob<Poster>(
                new Poster(id, "Day"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_IsCommitted_WhenRemovingRawDataAfterItFailed(IFreshMemories memories)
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
                new Scan(id, Guid.NewGuid()),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        // The second save replaces the raw data of the first, which the commit then removes.
        await branch.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([4])
                )
            )
        );
        await branch.Save(
            new AsBlob<Poster>(
                new Poster(id, "Day"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_ReadsTheRawDataNoFurtherThanItsCaller(IFreshMemories memories)
    {
        var asked = new List<int>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new ReadSizeNotingContents(new RamContents(), asked)
        );
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task ScopeBranch_Save_Throws_ForABlobTheScopeOfItsTypeForbidsWriting(IFreshMemories memories)
    {
        var branch =
            new ScopedMemory(
                memories.Memory(new EmptyWarps()),
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new ScanOwnerScope(Guid.NewGuid())
                    )
            )
                .Branches()
                .Branch();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await branch.Save(
                new AsBlob<Scan>(
                    new Scan(Guid.NewGuid(), Guid.NewGuid()),
                    new GivenContent(
                        new MemoryStream([1, 2])
                    )
                )
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task ScopeBranch_Delete_Throws_ForABlobTheScopeOfItsTypeForbidsDeleting(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Scan>(
                new Scan(id, Guid.NewGuid()),
                new GivenContent(
                    new MemoryStream([1, 2])
                )
            )
        );
        await seeding.Commit();
        var branch =
            new ScopedMemory(
                memory,
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new ScanOwnerScope(Guid.NewGuid())
                    )
            )
                .Branches()
                .Branch();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () => await branch.Delete<AsBlob<Scan>>(id));
    }
}
