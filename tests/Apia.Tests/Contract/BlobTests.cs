using System.Text;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared;
using Apia.Test.Shared.Planting;
using Apia.Tests.Backend;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Planting;
using Apia.Tests.Scoping;
using Apia.Tests.Storing;
using Replycate;
using Xunit;

namespace Apia.Tests.Contract;

public sealed class BlobTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Entities_Entity_StreamsTheSavedBytes_WhenCommitted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var raw = Enumerable.Range(0, 300_000)
            .Select(index => (byte)(index * 7 % 251))
            .ToArray();
        var id = Guid.NewGuid();
        var branch = memory.NewBranch();
        await branch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream(raw)
        );
        await AssertBranch.Commits(() => branch.Commit());
        var blob = await memory.Entities<IBlob<Poster>>()
            .Entity(id)
            .Match(found => found, _ => throw new InvalidOperationException("NoSuch<Guid>"));
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal(raw, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Entities_Entity_StreamsWithTheLengthOfTheRawData_WhenCommitted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var raw = Enumerable.Range(0, 300_000)
            .Select(index => (byte)(index * 7 % 251))
            .ToArray();
        var id = Guid.NewGuid();
        var branch = memory.NewBranch();
        await branch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream(raw)
        );
        await AssertBranch.Commits(() => branch.Commit());
        var blob = await memory.Entities<IBlob<Poster>>()
            .Entity(id)
            .Match(found => found, _ => throw new InvalidOperationException("NoSuch<Guid>"));
        await using var stream = await blob.RawData();

        Assert.Equal(raw.Length, stream.Length);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Entities_Entity_StreamsFromTheOffsetSoughtTo_WhenCommitted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var raw = Enumerable.Range(0, 300_000)
            .Select(index => (byte)(index * 7 % 251))
            .ToArray();
        var id = Guid.NewGuid();
        var branch = memory.NewBranch();
        await branch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream(raw)
        );
        await AssertBranch.Commits(() => branch.Commit());
        var blob = await memory.Entities<IBlob<Poster>>()
            .Entity(id)
            .Match(found => found, _ => throw new InvalidOperationException("NoSuch<Guid>"));
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        stream.Seek(131_077, SeekOrigin.Begin);
        await stream.CopyToAsync(copy);

        Assert.Equal(raw[131_077..], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Entities_Entity_StreamsAgainFromTheStart_WhenSoughtBackAfterReadingToTheEnd(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var raw = Enumerable.Range(0, 300_000)
            .Select(index => (byte)(index * 7 % 251))
            .ToArray();
        var id = Guid.NewGuid();
        var branch = memory.NewBranch();
        await branch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream(raw)
        );
        await AssertBranch.Commits(() => branch.Commit());
        var blob = await memory.Entities<IBlob<Poster>>()
            .Entity(id)
            .Match(found => found, _ => throw new InvalidOperationException("NoSuch<Guid>"));
        await using var stream = await blob.RawData();
        await stream.CopyToAsync(Stream.Null);
        using var copy = new MemoryStream();
        stream.Seek(0, SeekOrigin.Begin);
        await stream.CopyToAsync(copy);

        Assert.Equal(raw, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Entities_Entity_StreamsNoBytes_WhenEmptyRawDataWasCommitted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var branch = memory.NewBranch();
        await branch.SaveBlob(
            new Poster(id, "Blank"),
            new MemoryStream()
        );
        await AssertBranch.Commits(() => branch.Commit());
        var blob = await memory.Entities<IBlob<Poster>>()
            .Entity(id)
            .Match(found => found, _ => throw new InvalidOperationException("NoSuch<Guid>"));
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Empty(copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Entities_Entity_GivesTheSavedDetails_WhenCommitted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var branch = memory.NewBranch();
        await branch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([1, 2, 3])
        );
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            new Poster(id, "Night"),
            await memory.Entities<IBlob<Poster>>()
                .Entity(id)
                .Match(found => found.Details(), _ => throw new InvalidOperationException("NoSuch<Guid>"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Entities_Entity_StreamsTheLaterBytes_WhenSavedTwice(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var firstBranch = memory.NewBranch();
        await firstBranch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([1, 2, 3])
        );
        await AssertBranch.Commits(() => firstBranch.Commit());
        var secondBranch = memory.NewBranch();
        await secondBranch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([4, 5])
        );
        await AssertBranch.Commits(() => secondBranch.Commit());
        var blob = await memory.Entities<IBlob<Poster>>()
            .Entity(id)
            .Match(found => found, _ => throw new InvalidOperationException("NoSuch<Guid>"));
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal(new byte[] { 4, 5 }, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Entities_Entity_StreamsItsOwnBytes_WhenTwoDifferentBlobsShareAnId(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var branch = memory.NewBranch();
        await branch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([1, 2])
        );
        await branch.SaveBlob(
            new Scan(id, Guid.NewGuid()),
            new MemoryStream([3])
        );
        await AssertBranch.Commits(() => branch.Commit());
        var blob = await memory.Entities<IBlob<Poster>>()
            .Entity(id)
            .Match(found => found, _ => throw new InvalidOperationException("NoSuch<Guid>"));
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal(new byte[] { 1, 2 }, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task BranchRecall_Entity_StreamsTheStagedBytes_BeforeTheCommit(IFreshMemories memories)
    {
        var id = Guid.NewGuid();
        var branch = memories.Memory(new EmptyWarps())
            .NewBranch();
        await branch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([9, 8, 7])
        );
        var blob = await branch.Entities<IBlob<Poster>>()
            .Entity(id)
            .Match(found => found, _ => throw new InvalidOperationException("NoSuch<Guid>"));
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal(new byte[] { 9, 8, 7 }, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Entities_All_StreamsEveryCommittedBlob(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var branch = memory.NewBranch();
        await branch.SaveBlob(
            new Poster(Guid.NewGuid(), "Night"),
            new MemoryStream([1])
        );
        await branch.SaveBlob(
            new Poster(Guid.NewGuid(), "Day"),
            new MemoryStream([2])
        );
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            2,
            (
                await memory.Entities<IBlob<Poster>>()
                    .All()
                    .ToListAsync()
            ).Count
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Entities_All_StreamsEachBlobItsOwnBytes_WhenOneCommitSavedHundreds(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var branch = memory.NewBranch();
        foreach (var index in Enumerable.Range(0, 200))
            await branch.SaveBlob(
                new Poster(Guid.NewGuid(), $"poster-{index}"),
                new MemoryStream(Encoding.UTF8.GetBytes($"poster-{index}"))
            );
        await AssertBranch.Commits(() => branch.Commit());
        var matchCount = 0;
        await foreach (var blob in
            memory.Entities<IBlob<Poster>>()
                .All()
        )
        {
            using var reader = new StreamReader(await blob.RawData());
            matchCount += await reader.ReadToEndAsync() == blob.Details().Title ? 1 : 0;
        }

        Assert.Equal(200, matchCount);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Entities_Entity_ReturnsNotFound_WhenSavedAndNotCommitted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await memory.NewBranch()
            .SaveBlob(
                new Poster(id, "Night"),
                new MemoryStream([1, 2, 3])
            );

        Assert.True(
            await memory.Entities<IBlob<Poster>>()
                .Entity(id)
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Entities_Entity_ReturnsNotFound_WhenTheCommitWentStale(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var plantingBranch = memory.NewBranch();
        await plantingBranch.Save(user);
        await AssertBranch.Commits(() => plantingBranch.Commit());
        var stale = memory.NewBranch();
        await stale.Entities<User>()
            .Entity(user.UserId);
        var overtakingBranch = memory.NewBranch();
        await overtakingBranch.Save(user with { Username = "Ralph" });
        await AssertBranch.Commits(() => overtakingBranch.Commit());
        var id = Guid.NewGuid();
        await stale.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([1, 2, 3])
        );
        _ = await stale.Commit();

        Assert.True(
            await memory.Entities<IBlob<Poster>>()
                .Entity(id)
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_ReturnsNotFound_WhenTheCommitFailed(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps(), new ReadOnlyStore<Comment>());
        var id = Guid.NewGuid();
        var failingBranch = memory.NewBranch();
        await failingBranch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([1, 2, 3])
        );
        await failingBranch.Save(new Comment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "refused", DateTime.UnixEpoch));
        await Record.ExceptionAsync(failingBranch.Commit);

        Assert.True(
            await memory.Entities<IBlob<Poster>>()
                .Entity(id)
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Branch_Commit_IsStale_WhenABlobItReadChangedSince(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var plantingBranch = memory.NewBranch();
        await plantingBranch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([1])
        );
        await AssertBranch.Commits(() => plantingBranch.Commit());
        var stale = memory.NewBranch();
        await stale.Entities<IBlob<Poster>>()
            .Entity(id);
        var overtakingBranch = memory.NewBranch();
        await overtakingBranch.SaveBlob(
            new Poster(id, "Day"),
            new MemoryStream([2])
        );
        await AssertBranch.Commits(() => overtakingBranch.Commit());
        await stale.Save(new Concert(Guid.NewGuid(), "Gig", id));

        Assert.True(
            await stale.Commit()
                .Match(_ => false, stale => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Entities_Entity_FindsTheBlobAnEntityRefersTo_WhenBothWereCommittedTogether(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var concert = new Concert(Guid.NewGuid(), "Gig", Guid.NewGuid());
        var branch = memory.NewBranch();
        await branch.Save(concert);
        await branch.SaveBlob(
            new Poster(concert.PosterId, "Gig"),
            new MemoryStream([1, 2])
        );
        await AssertBranch.Commits(() => branch.Commit());
        var poster = await memory.Entities<Concert>()
            .Entity(concert.ConcertId)
            .Match(found => found.PosterId, _ => throw new InvalidOperationException("NoSuch<Guid>"));

        Assert.True(
            await memory.Entities<IBlob<Poster>>()
                .Entity(poster)
                .Match(blob => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Entities_Entity_FindsNeitherEntityNorBlob_WhenTheirCommitWentStale(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var plantingBranch = memory.NewBranch();
        await plantingBranch.Save(user);
        await AssertBranch.Commits(() => plantingBranch.Commit());
        var stale = memory.NewBranch();
        await stale.Entities<User>()
            .Entity(user.UserId);
        var overtakingBranch = memory.NewBranch();
        await overtakingBranch.Save(user with { Username = "Ralph" });
        await AssertBranch.Commits(() => overtakingBranch.Commit());
        var concert = new Concert(Guid.NewGuid(), "Gig", Guid.NewGuid());
        await stale.Save(concert);
        await stale.SaveBlob(
            new Poster(concert.PosterId, "Gig"),
            new MemoryStream([1, 2])
        );
        _ = await stale.Commit();
        var entity = await memory.Entities<Concert>()
            .Entity(concert.ConcertId)
            .Match(concert => true, _ => false);

        Assert.Equal(
            (false, false),
            (
                entity,
                await memory.Entities<IBlob<Poster>>()
                    .Entity(concert.PosterId)
                    .Match(blob => true, _ => false)
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Save_ReadsTheRawDataInBoundedChunks(IFreshMemories memories)
    {
        var askedCounts = new List<int>();
        await memories.Memory(new EmptyWarps())
            .NewBranch()
            .SaveBlob(
                new Poster(Guid.NewGuid(), "Night"),
                new ReadSizeNotingStream(new byte[1_000_000], askedCounts)
            );

        Assert.InRange(askedCounts.Max(), 1, 81920);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public void Entities_Matching_IsRefused_OnBlobs(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());

        Assert.Throws<InvalidOperationException>(() =>
            memory.Entities<IBlob<Poster>>()
                .Matching(blob => blob.Details().Title == "Night")
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public void BranchRecall_Matching_IsRefused_OnBlobs(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());

        Assert.Throws<InvalidOperationException>(() =>
            memory.NewBranch()
                .Entities<IBlob<Poster>>()
                .Matching(blob => blob.Details().Title == "Night")
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Entities_Entity_FindsTheBlob_WhenTheEntityReferringToItWasDeleted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var concert = new Concert(Guid.NewGuid(), "Gig", Guid.NewGuid());
        var plantingBranch = memory.NewBranch();
        await plantingBranch.Save(concert);
        await plantingBranch.SaveBlob(
            new Poster(concert.PosterId, "Gig"),
            new MemoryStream([1, 2])
        );
        await AssertBranch.Commits(() => plantingBranch.Commit());
        var deletingBranch = memory.NewBranch();
        await deletingBranch.Delete<Concert>(concert.ConcertId);
        await AssertBranch.Commits(() => deletingBranch.Commit());

        Assert.True(
            await memory.Entities<IBlob<Poster>>()
                .Entity(concert.PosterId)
                .Match(blob => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Entities_Entity_ReturnsNotFound_WhenTheBlobWasDeleted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var plantingBranch = memory.NewBranch();
        await plantingBranch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([1, 2])
        );
        await AssertBranch.Commits(() => plantingBranch.Commit());
        var deletingBranch = memory.NewBranch();
        await deletingBranch.Delete<IBlob<Poster>>(id);
        await AssertBranch.Commits(() => deletingBranch.Commit());

        Assert.True(
            await memory.Entities<IBlob<Poster>>()
                .Entity(id)
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task ScopedRecall_Entity_ReturnsNotFound_ForABlobTheScopeOfItsDetailsExcludes(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var plantingBranch = memory.NewBranch();
        await plantingBranch.SaveBlob(
            new Scan(id, Guid.NewGuid()),
            new MemoryStream([1, 2])
        );
        await AssertBranch.Commits(() => plantingBranch.Commit());

        Assert.True(
            await memory.Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, Guid.NewGuid()))
                .Entities<IBlob<Scan>>()
                .Entity(id)
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task ScopedRecall_Entity_FindsABlobNoScopeCovers(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var plantingBranch = memory.NewBranch();
        await plantingBranch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([1, 2])
        );
        await AssertBranch.Commits(() => plantingBranch.Commit());

        Assert.True(
            await memory.Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, Guid.NewGuid()))
                .Entities<IBlob<Poster>>()
                .Entity(id)
                .Match(blob => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_KeepsTheRawData_InTheContentsTheMemoryWasGiven(IFreshMemories memories)
    {
        var writtenLocations = new List<Guid>();
        var given = new RamContents();
        var branch = memories.Memory(
            new EmptyWarps(),
            new RWChangeNotingContents(given, writtenLocations, [])
        ).NewBranch();
        await branch.SaveBlob(
            new Poster(Guid.NewGuid(), "Night"),
            new MemoryStream([4, 5, 6])
        );
        await AssertBranch.Commits(() => branch.Commit());
        await using var kept = await given.RawData(writtenLocations.Single());
        using var copy = new MemoryStream();
        await kept.CopyToAsync(copy);

        Assert.Equal([4, 5, 6], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_RemovesTheRawDataOfEveryBlobItReplaced_WhenItReplacedMany(IFreshMemories memories)
    {
        var writtenLocations = new List<Guid>();
        var removed = new List<Guid>();
        var ids = Enumerable.Range(0, 20)
            .Select(_ => Guid.NewGuid())
            .ToList();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RWChangeNotingContents(new RamContents(), writtenLocations, removed)
        );
        var savingBranch = memory.NewBranch();
        foreach (var id in ids)
            await savingBranch.SaveBlob(
                new Poster(id, "Night"),
                new MemoryStream([1])
            );
        await AssertBranch.Commits(() => savingBranch.Commit());
        var replacingBranch = memory.NewBranch();
        foreach (var id in ids)
            await replacingBranch.SaveBlob(
                new Poster(id, "Night"),
                new MemoryStream([2])
            );
        await AssertBranch.Commits(() => replacingBranch.Commit());

        Assert.Equal(
            writtenLocations.Take(20)
                .Order(),
            removed.Order()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_LeavesTheRawDataOfOneBlobAlone_WhenSeveralReplacedItAtOnce(IFreshMemories memories)
    {
        var writtenLocations = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RWChangeNotingContents(new RamContents(), writtenLocations, removed)
        );
        var id = Guid.NewGuid();
        var plantingBranch = memory.NewBranch();
        await plantingBranch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([1])
        );
        await AssertBranch.Commits(() => plantingBranch.Commit());
        var replacingMemorizing = new List<IBranch>();
        for (var number = 0; number < 16; number++)
        {
            var branch = memory.NewBranch();
            await branch.SaveBlob(
                new Poster(id, "Day"),
                new MemoryStream([2])
            );
            replacingMemorizing.Add(branch);
        }
        await Task.WhenAll(replacingMemorizing.Select(branch => Task.Run(branch.Commit)));

        Assert.Single(writtenLocations.Except(removed));
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Branch_Commit_IsStale_WhenABlobItSavedWasReplacedSince(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var lateBranch = memory.NewBranch();
        await lateBranch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([1])
        );
        var overtakingBranch = memory.NewBranch();
        await overtakingBranch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([2])
        );
        await AssertBranch.Commits(() => overtakingBranch.Commit());

        Assert.True(
            await lateBranch.Commit()
                .Match(_ => false, stale => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Branch_Commit_IsStale_WhenABlobItDeletedWasReplacedSince(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var plantingBranch = memory.NewBranch();
        await plantingBranch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([1])
        );
        await AssertBranch.Commits(() => plantingBranch.Commit());
        var lateBranch = memory.NewBranch();
        await lateBranch.Delete<IBlob<Poster>>(id);
        var overtakingBranch = memory.NewBranch();
        await overtakingBranch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([2])
        );
        await AssertBranch.Commits(() => overtakingBranch.Commit());

        Assert.True(
            await lateBranch.Commit()
                .Match(_ => false, stale => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_StreamsTheCommittedBytes_WhenABranchCommittedAfterItsSaveFailed(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var plantingBranch = memory.NewBranch();
        await plantingBranch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([1, 2, 3])
        );
        await AssertBranch.Commits(() => plantingBranch.Commit());
        var branch = memory.NewBranch();
        await Record.ExceptionAsync(() =>
            branch.SaveBlob(
                new Poster(id, "Day"),
                new StoredContent(new RamContents(), Guid.NewGuid())
            )
        );
        await AssertBranch.Commits(() => branch.Commit());
        var blob = await memory.Entities<IBlob<Poster>>()
            .Entity(id)
            .Match(found => found, _ => throw new InvalidOperationException("NoSuch<Guid>"));
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_StreamsTheCommittedBytes_WhenTheAnswerOfTheCommitWasLost(IFreshMemories memories)
    {
        var memory = new BlobMemory<Album>(
            new RamContents(),
            new AsIdentity<Album>(album => album.AlbumId),
            new AnswerLosingMemory(memories.Memory(new EmptyWarps()))
        );
        var id = Guid.NewGuid();
        var branch = memory.NewBranch();
        await branch.SaveBlob(
            new Album(id, "Night", [], DayOfWeek.Friday),
            new MemoryStream([1, 2, 3])
        );
        await Record.ExceptionAsync(branch.Commit);
        var blob = await memory.Entities<IBlob<Album>>()
            .Entity(id)
            .Match(found => found, _ => throw new InvalidOperationException("NoSuch<Guid>"));
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_StreamsTheCommittedBytes_WhenTheAnswerOfTheCommitWasLostAndTheRecallLagsBehind(
        IFreshMemories memories
    )
    {
        var contents = new RamContents();
        var identity = new AsIdentity<Album>(album => album.AlbumId);
        var primary = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var branch = new BlobMemory<Album>(
            contents,
            identity,
            new AnswerLosingMemory(
                new AsMemory(
                    memories.Memory(new EmptyWarps())
                        .Recall(),
                    primary.Memorizing()
                )
            )
        ).NewBranch();
        await branch.SaveBlob(
            new Album(id, "Night", [], DayOfWeek.Friday),
            new MemoryStream([1, 2, 3])
        );
        await Record.ExceptionAsync(branch.Commit);
        var blob = await AssertMemory.Finds(() =>
            new BlobMemory<Album>(contents, identity, primary)
                .Entities<IBlob<Album>>()
                .Entity(id)
        );
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_LeavesAStoredPiece_WhenItsAnswerWasLostAndTheRecallLagsBehind(IFreshMemories memories)
    {
        var removed = new List<Guid>();
        var branch = new BlobMemory<Poster>(
            new RWChangeNotingContents(new RamContents(), [], removed),
            new AsIdentity<Poster>(poster => poster.PosterId),
            new AnswerLosingMemory(
                new AsMemory(
                    memories.Memory(new EmptyWarps())
                        .Recall(),
                    memories.Memory(new EmptyWarps())
                        .Memorizing()
                )
            )
        ).NewBranch();
        await branch.SaveBlob(
            new Poster(Guid.NewGuid(), "Night"),
            new PartialContent(new MemoryStream([1]), 0, 3)
        );
        await Record.ExceptionAsync(branch.Commit);

        Assert.Empty(removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_RemovesTheStagedRawData_WhenTheCommitWentStale(IFreshMemories memories)
    {
        var writtenLocations = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RWChangeNotingContents(new RamContents(), writtenLocations, removed)
        );
        var user = new User(Guid.NewGuid(), "Ada");
        var plantingBranch = memory.NewBranch();
        await plantingBranch.Save(user);
        await AssertBranch.Commits(() => plantingBranch.Commit());
        var stale = memory.NewBranch();
        await stale.Entities<User>()
            .Entity(user.UserId);
        var overtakingBranch = memory.NewBranch();
        await overtakingBranch.Save(user with { Username = "Ralph" });
        await AssertBranch.Commits(() => overtakingBranch.Commit());
        await stale.SaveBlob(
            new Poster(Guid.NewGuid(), "Night"),
            new MemoryStream([1, 2, 3])
        );
        _ = await stale.Commit();

        Assert.Equal(writtenLocations, removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_RemovesTheStagedRawData_WhenTheCommitFailed(IFreshMemories memories)
    {
        var writtenLocations = new List<Guid>();
        var removed = new List<Guid>();
        var failingBranch = new BlobMemory<Album>(
            new RWChangeNotingContents(new RamContents(), writtenLocations, removed),
            new AsIdentity<Album>(album => album.AlbumId),
            memories.Memory(new EmptyWarps(), new ReadOnlyStore<Comment>())
        ).NewBranch();
        await failingBranch.SaveBlob(
            new Album(Guid.NewGuid(), "Night", [], DayOfWeek.Friday),
            new MemoryStream([1, 2, 3])
        );
        await failingBranch.Save(new Comment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "refused", DateTime.UnixEpoch));
        await Record.ExceptionAsync(failingBranch.Commit);

        Assert.Equal(writtenLocations, removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_RemovesTheReplacedRawData_WhenACommittedBlobIsSavedAgain(IFreshMemories memories)
    {
        var writtenLocations = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RWChangeNotingContents(new RamContents(), writtenLocations, removed)
        );
        var id = Guid.NewGuid();
        var plantingBranch = memory.NewBranch();
        await plantingBranch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([1])
        );
        await AssertBranch.Commits(() => plantingBranch.Commit());
        var replacingBranch = memory.NewBranch();
        await replacingBranch.SaveBlob(
            new Poster(id, "Day"),
            new MemoryStream([2])
        );
        await AssertBranch.Commits(() => replacingBranch.Commit());

        Assert.Equal([writtenLocations[0]], removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_RemovesTheRawData_WhenTheBlobIsDeleted(IFreshMemories memories)
    {
        var writtenLocations = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RWChangeNotingContents(new RamContents(), writtenLocations, removed)
        );
        var id = Guid.NewGuid();
        var plantingBranch = memory.NewBranch();
        await plantingBranch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([1])
        );
        await AssertBranch.Commits(() => plantingBranch.Commit());
        var deletingBranch = memory.NewBranch();
        await deletingBranch.Delete<IBlob<Poster>>(id);
        await AssertBranch.Commits(() => deletingBranch.Commit());

        Assert.Equal(writtenLocations, removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_RemovesTheEarlierRawData_WhenItsBranchSavedTheBlobTwice(IFreshMemories memories)
    {
        var writtenLocations = new List<Guid>();
        var removed = new List<Guid>();
        var id = Guid.NewGuid();
        var branch = memories.Memory(
            new EmptyWarps(),
            new RWChangeNotingContents(new RamContents(), writtenLocations, removed)
        ).NewBranch();
        await branch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([1])
        );
        await branch.SaveBlob(
            new Poster(id, "Day"),
            new MemoryStream([2])
        );
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal([writtenLocations[0]], removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_RemovesTheRawData_WhenItsBranchSavedAndDeletedTheBlob(IFreshMemories memories)
    {
        var writtenLocations = new List<Guid>();
        var removed = new List<Guid>();
        var id = Guid.NewGuid();
        var branch = memories.Memory(
            new EmptyWarps(),
            new RWChangeNotingContents(new RamContents(), writtenLocations, removed)
        ).NewBranch();
        await branch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([1])
        );
        await branch.Delete<IBlob<Poster>>(id);
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(writtenLocations, removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_LeavesTheCommittedRawData_WhenTheCommitWentStale(IFreshMemories memories)
    {
        var writtenLocations = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RWChangeNotingContents(new RamContents(), writtenLocations, removed)
        );
        var id = Guid.NewGuid();
        var plantingBranch = memory.NewBranch();
        await plantingBranch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([1])
        );
        await AssertBranch.Commits(() => plantingBranch.Commit());
        var stale = memory.NewBranch();
        await stale.Entities<IBlob<Poster>>()
            .Entity(id);
        await stale.Delete<IBlob<Poster>>(id);
        var overtakingBranch = memory.NewBranch();
        await overtakingBranch.SaveBlob(
            new Poster(id, "Day"),
            new MemoryStream([2])
        );
        await AssertBranch.Commits(() => overtakingBranch.Commit());
        _ = await stale.Commit();

        Assert.Equal([writtenLocations[0]], removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Branch_Commit_NamesTheBlob_AmongWhatItWrote(IFreshMemories memories)
    {
        var id = Guid.NewGuid();
        var branch = memories.Memory(new EmptyWarps())
            .NewBranch();
        await branch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([1])
        );

        Assert.Equal(
            [
                new Changed(typeof(IBlob<Poster>), id)
            ],
            await branch.Commit()
                .Match(committed => committed.Changes, stale => stale.Changes)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Branch_Commit_NamesTheBlob_ItsReadHasMovedOf(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var plantingBranch = memory.NewBranch();
        await plantingBranch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([1])
        );
        await AssertBranch.Commits(() => plantingBranch.Commit());
        var stale = memory.NewBranch();
        await stale.Entities<IBlob<Poster>>()
            .Entity(id);
        await stale.Save(new Concert(Guid.NewGuid(), "Gig", id));
        var overtakingBranch = memory.NewBranch();
        await overtakingBranch.SaveBlob(
            new Poster(id, "Day"),
            new MemoryStream([2])
        );
        await AssertBranch.Commits(() => overtakingBranch.Commit());

        Assert.Equal(
            [
                new Changed(typeof(IBlob<Poster>), id)
            ],
            await stale.Commit()
                .Match(_ => [], outcome => outcome.Changes)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Projection_FindsEveryBlob_ThroughTheRecallItIsHanded(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var branch = memory.NewBranch();
        await branch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([1])
        );
        await branch.SaveBlob(
            new Scan(id, Guid.NewGuid()),
            new MemoryStream([2])
        );
        await AssertBranch.Commits(() => branch.Commit());

        Assert.True(
            await memory.Recall()
                .Projection(
                    new AsProjectionQuery<bool>(async recall =>
                    {
                        var hasPoster = await recall.Entities<IBlob<Poster>>()
                            .Entity(id)
                            .Match(blob => true, _ => false);
                        return hasPoster && await recall.Entities<IBlob<Scan>>()
                            .Entity(id)
                            .Match(blob => true, _ => false);
                    })
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task BranchProjection_FindsABlob_BeforeTheCommit(IFreshMemories memories)
    {
        var id = Guid.NewGuid();
        var branch = memories.Memory(new EmptyWarps())
            .NewBranch();
        await branch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([1])
        );

        Assert.True(
            await branch.Recall()
                .Projection(
                    new AsProjectionQuery<bool>(async recall =>
                        await recall.Entities<IBlob<Poster>>()
                            .Entity(id)
                            .Match(blob => true, _ => false)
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
            new FirstRemovalFailingContents(new RamContents())
        );
        var id = Guid.NewGuid();
        var branch = memory.NewBranch();
        await branch.SaveBlob(
            new Scan(id, Guid.NewGuid()),
            new MemoryStream([1, 2, 3])
        );
        await branch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([4])
        );
        await branch.SaveBlob(
            new Poster(id, "Day"),
            new MemoryStream([5])
        );
        await Record.ExceptionAsync(branch.Commit);
        var blob = await memory.Entities<IBlob<Scan>>()
            .Entity(id)
            .Match(found => found, _ => throw new InvalidOperationException("NoSuch<Guid>"));
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_IsCommitted_WhenRemovingRawDataAfterItFailed(IFreshMemories memories)
    {
        var id = Guid.NewGuid();
        var branch = memories.Memory(
            new EmptyWarps(),
            new FirstRemovalFailingContents(new RamContents())
        ).NewBranch();
        await branch.SaveBlob(
            new Scan(id, Guid.NewGuid()),
            new MemoryStream([1, 2, 3])
        );
        await branch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream([4])
        );
        await branch.SaveBlob(
            new Poster(id, "Day"),
            new MemoryStream([5])
        );

        Assert.True(
            await branch.Commit()
                .Match(committed => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_ReadsTheRawDataNoFurtherThanItsCaller(IFreshMemories memories)
    {
        var askedCounts = new List<int>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new ReadSizeNotingContents(new RamContents(), askedCounts)
        );
        var id = Guid.NewGuid();
        var branch = memory.NewBranch();
        await branch.SaveBlob(
            new Poster(id, "Night"),
            new MemoryStream(new byte[1_000_000])
        );
        await AssertBranch.Commits(() => branch.Commit());
        var blob = await memory.Entities<IBlob<Poster>>()
            .Entity(id)
            .Match(found => found, _ => throw new InvalidOperationException("NoSuch<Guid>"));
        await using var stream = await blob.RawData();
        await stream.ReadExactlyAsync(new byte[16]);

        Assert.InRange(askedCounts.Sum(), 16, 81920);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task ScopeBranch_Save_Throws_ForABlobTheScopeOfItsDetailsForbidsWriting(IFreshMemories memories)
    {
        var branch =
            memories.Memory(new EmptyWarps())
                .Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, Guid.NewGuid()))
                .NewBranch();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await branch.SaveBlob(
                new Scan(Guid.NewGuid(), Guid.NewGuid()),
                new MemoryStream([1, 2])
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task ScopeBranch_Delete_Throws_ForABlobTheScopeOfItsDetailsForbidsDeleting(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var plantingBranch = memory.NewBranch();
        await plantingBranch.SaveBlob(
            new Scan(id, Guid.NewGuid()),
            new MemoryStream([1, 2])
        );
        await AssertBranch.Commits(() => plantingBranch.Commit());
        var branch =
            memory.Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, Guid.NewGuid()))
                .NewBranch();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () => await branch.Delete<IBlob<Scan>>(id));
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task ScopedBranch_Delete_Throws_WhenThePieceOfAnotherOwnerCameFirst(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var laterOwner = Guid.NewGuid();
        foreach (var owner in new[] { Guid.NewGuid(), laterOwner })
        {
            var branch = memory.NewBranch();
            await branch.SaveBlob(
                new Scan(id, owner),
                new PartialContent(new MemoryStream([1, 2]), 0, 4)
            );
            await AssertBranch.Commits(() => branch.Commit());
        }

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            memory.Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, laterOwner))
                .NewBranch()
                .Delete<IBlob<Scan>>(id)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_Throws_WhenACommitReplacedItsDetailsSinceItWasRead(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantableBlob<Poster>(
            new Poster(id, "Night"),
            [1, 2, 3]
        ).Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .Entity(id)
            .Match(found => found, _ => throw new InvalidOperationException("NoSuch<Guid>"));
        await new PlantableBlob<Poster>(
            new Poster(id, "Day"),
            [4, 5, 6]
        ).Plant(memory);

        Assert.Contains(
            "Read the blob again",
            (await Assert.ThrowsAsync<InvalidOperationException>(blob.RawData)).Message
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_GivesTheLaterBytes_WhenACommitReplacedOnlyItsRawDataSinceItWasRead(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantableBlob<Poster>(
            new Poster(id, "Night"),
            [1, 2, 3]
        ).Plant(memory);
        var blob = await memory.Entities<IBlob<Poster>>()
            .Entity(id)
            .Match(found => found, _ => throw new InvalidOperationException("NoSuch<Guid>"));
        await new PlantableBlob<Poster>(
            new Poster(id, "Night"),
            [4, 5, 6]
        ).Plant(memory);
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([4, 5, 6], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task ScopedRecall_Matching_FindsTheDetailsOfTheBlobsTheScopeIncludes(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var owner = Guid.NewGuid();
        var owned = new Scan(Guid.NewGuid(), owner);
        var branch = memory.NewBranch();
        foreach (var scan in new[] { owned, new Scan(Guid.NewGuid(), Guid.NewGuid()) })
            await branch.Save(
                new AsBlob<Scan>(
                    scan,
                    new GivenContent(new MemoryStream([1]))
                )
            );
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            [owned],
            await memory.Scoped(new OwnerScopes<Scan>(scan => scan.OwnerId, owner))
                .Entities<Scan>()
                .Matching(scan => scan.ScanId != Guid.Empty)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Memory_KeepsSeveralBlobs_OfOneEntity(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var concert = Guid.NewGuid();
        await new PlantableBlob<Recording>(
            new Recording(Guid.NewGuid(), concert, DateTime.UnixEpoch, 60m, ["Ada"]),
            [1]
        ).Plant(memory);
        await new PlantableBlob<Recording>(
            new Recording(Guid.NewGuid(), concert, DateTime.UnixEpoch, 90m, ["Ada"]),
            [2]
        ).Plant(memory);
        using var copy = new MemoryStream();
        await foreach (var recording in
            memory.Entities<Recording>()
                .Matching(recording => recording.ConcertId == concert)
        )
        {
            var blob = await memory.Entities<IBlob<Recording>>()
                .Entity(recording.RecordingId)
                .Match(found => found, _ => throw new InvalidOperationException("NoSuch<Guid>"));
            await using var stream = await blob.RawData();
            await stream.CopyToAsync(copy);
        }

        Assert.Equal(
            new byte[] { 1, 2 },
            copy.ToArray()
                .Order()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_GivesItsBytes_ForDetailsHoldingATimeADecimalAndAnArray(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantableBlob<Recording>(
            new Recording(id, Guid.NewGuid(), DateTime.UtcNow, 61.50m, ["Ada", "Grace"]),
            [7, 8]
        ).Plant(memory);
        var blob = await memory.Entities<IBlob<Recording>>()
            .Entity(id)
            .Match(found => found, _ => throw new InvalidOperationException("NoSuch<Guid>"));
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([7, 8], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_GivesItsBytes_AfterItsDetailsAloneWereSaved(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantableBlob<Poster>(
            new Poster(id, "Night"),
            [1, 2, 3]
        ).Plant(memory);
        var branch = memory.NewBranch();
        await branch.Save(new Poster(id, "Day"));
        await AssertBranch.Commits(() => branch.Commit());
        var blob = await memory.Entities<IBlob<Poster>>()
            .Entity(id)
            .Match(found => found, _ => throw new InvalidOperationException("NoSuch<Guid>"));
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Branch_Save_Throws_ForDetailsWithoutABlob(IFreshMemories memories)
    {
        var branch = memories.Memory(new EmptyWarps())
            .NewBranch();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            branch.Save(new Poster(Guid.NewGuid(), "Night"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_RemovesTheRawData_WhenTheDetailsAloneWereDeleted(IFreshMemories memories)
    {
        var writtenLocations = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new RWChangeNotingContents(new RamContents(), writtenLocations, removed)
        );
        var id = Guid.NewGuid();
        await new PlantableBlob<Poster>(
            new Poster(id, "Night"),
            [1]
        ).Plant(memory);
        var branch = memory.NewBranch();
        await branch.Delete<Poster>(id);
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(writtenLocations, removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Blob_RawData_GivesTheStoredBytes_WhenACommitFailed_ThatAlsoSavedDetailsAlone(IFreshMemories memories)
    {
        var contents = new RamContents();
        var identity = new AsIdentity<Album>(album => album.AlbumId);
        var inner = memories.Memory(new EmptyWarps());
        var memory = new BlobMemory<Album>(contents, identity, inner);
        var id = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        await new Scenario(
            new PlantableBlob<Album>(new Album(id, "Night", [], DayOfWeek.Friday), [1, 2, 3]),
            new PlantableBlob<Album>(new Album(otherId, "Dawn", [], DayOfWeek.Friday), [4])
        ).Plant(memory);
        var branch = new BlobMemory<Album>(
            contents,
            identity,
            new CommitFailingMemory(inner)
        ).NewBranch();
        await branch.Save(new Album(otherId, "Dusk", [], DayOfWeek.Friday));
        await branch.SaveBlob(
            new Album(id, "Night", [], DayOfWeek.Friday),
            new MemoryStream([7, 8, 9])
        );
        await Record.ExceptionAsync(branch.Commit);
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Album>>()
                .Entity(id)
        );
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_GivesTheStoredBytes_WhenABranchCommittedAfterItsDetailsWereRefused(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantableBlob<Poster>(
            new Poster(id, "Night"),
            [1, 2, 3]
        ).Plant(memory);
        var branch = memory.NewBranch();
        await Record.ExceptionAsync(() =>
            branch.SaveBlob(
                new Poster(id, "D\0y"),
                new MemoryStream([7, 8])
            )
        );
        await AssertBranch.Commits(() => branch.Commit());
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshBlobMemoriesBundle))]
    public async Task Blob_RawData_GivesTheStoredBytes_WhenABranchCommittedAfterDetailsAloneWereRefused(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantableBlob<Poster>(
            new Poster(id, "Night"),
            [1, 2, 3]
        ).Plant(memory);
        var branch = memory.NewBranch();
        await Record.ExceptionAsync(() =>
            branch.Save(new Poster(id, "D\0y"))
        );
        await AssertBranch.Commits(() => branch.Commit());
        var blob = await AssertMemory.Finds(() =>
            memory.Entities<IBlob<Poster>>()
                .Entity(id)
        );
        await using var stream = await blob.RawData();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }
}
