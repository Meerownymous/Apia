using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Backend;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Scoping;
using Apia.Tests.Storing;
using System.Text;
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
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream(raw)
                )
            )
        );
        await branch.Commit();
        var blob = await memory.Entity<IBlob<Poster>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var stream = await blob.Stream();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal(raw, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_StreamsWithTheLengthOfTheRawData_WhenCommitted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var raw = Enumerable.Range(0, 300_000)
            .Select(index => (byte)(index * 7 % 251))
            .ToArray();
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream(raw)
                )
            )
        );
        await branch.Commit();
        var blob = await memory.Entity<IBlob<Poster>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var stream = await blob.Stream();

        Assert.Equal(raw.Length, stream.Length);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_StreamsFromTheOffsetSoughtTo_WhenCommitted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var raw = Enumerable.Range(0, 300_000)
            .Select(index => (byte)(index * 7 % 251))
            .ToArray();
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream(raw)
                )
            )
        );
        await branch.Commit();
        var blob = await memory.Entity<IBlob<Poster>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var stream = await blob.Stream();
        using var copy = new MemoryStream();
        stream.Seek(131_077, SeekOrigin.Begin);
        await stream.CopyToAsync(copy);

        Assert.Equal(raw[131_077..], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_StreamsAgainFromTheStart_WhenSoughtBackAfterReadingToTheEnd(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var raw = Enumerable.Range(0, 300_000)
            .Select(index => (byte)(index * 7 % 251))
            .ToArray();
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream(raw)
                )
            )
        );
        await branch.Commit();
        var blob = await memory.Entity<IBlob<Poster>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var stream = await blob.Stream();
        await stream.CopyToAsync(Stream.Null);
        using var copy = new MemoryStream();
        stream.Seek(0, SeekOrigin.Begin);
        await stream.CopyToAsync(copy);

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
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Blank"),
                new GivenContent(new MemoryStream())
            )
        );
        await branch.Commit();
        var blob = await memory.Entity<IBlob<Poster>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var stream = await blob.Stream();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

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
        await branch.Save<IBlob<Poster>>(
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
            await memory.Entity<IBlob<Poster>>(id)
                .Match(found => found.Details(), _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_StreamsTheLaterBytes_WhenSavedTwice(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var firstBranch = memory.Branches()
            .Branch();
        await firstBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        await firstBranch.Commit();
        var secondBranch = memory.Branches()
            .Branch();
        await secondBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([4, 5])
                )
            )
        );
        await secondBranch.Commit();
        var blob = await memory.Entity<IBlob<Poster>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var stream = await blob.Stream();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal(new byte[] { 4, 5 }, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_StreamsItsOwnBytes_WhenTwoDifferentBlobsShareAnId(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1, 2])
                )
            )
        );
        await branch.Save<IBlob<Scan>>(
            new AsBlob<Scan>(
                new Scan(id, Guid.NewGuid()),
                new GivenContent(
                    new MemoryStream([3])
                )
            )
        );
        await branch.Commit();
        var blob = await memory.Entity<IBlob<Poster>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var stream = await blob.Stream();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal(new byte[] { 1, 2 }, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task BranchRecall_Entity_StreamsTheStagedBytes_BeforeTheCommit(IFreshMemories memories)
    {
        var id = Guid.NewGuid();
        var branch = memories.Memory(new EmptyWarps())
            .Branches()
            .Branch();
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([9, 8, 7])
                )
            )
        );
        var blob = await branch.Entity<IBlob<Poster>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var stream = await blob.Stream();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal(new byte[] { 9, 8, 7 }, copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_All_StreamsEveryCommittedBlob(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var branch = memory.Branches()
            .Branch();
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(Guid.NewGuid(), "Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await branch.Save<IBlob<Poster>>(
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
                await memory.All<IBlob<Poster>>()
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
            await branch.Save<IBlob<Poster>>(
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
        var matchCount = 0;
        await foreach (var blob in
            memory.All<IBlob<Poster>>()
        )
        {
            using var reader = new StreamReader(
                await blob.Stream()
            );
            matchCount += await reader.ReadToEndAsync() == blob.Details().Title ? 1 : 0;
        }

        Assert.Equal(200, matchCount);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_ReturnsNotFound_WhenSavedAndNotCommitted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await memory.Branches()
            .Branch()
            .Save<IBlob<Poster>>(
                new AsBlob<Poster>(
                    new Poster(id, "Night"),
                    new GivenContent(
                        new MemoryStream([1, 2, 3])
                    )
                )
            );

        Assert.True(
            await memory.Entity<IBlob<Poster>>(id)
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_ReturnsNotFound_WhenTheCommitWentStale(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(user);
        await seedingBranch.Commit();
        var stale = memory.Branches()
            .Branch();
        await stale.Entity<User>(user.UserId);
        var overtakingBranch = memory.Branches()
            .Branch();
        await overtakingBranch.Save(user with { Username = "Ralph" });
        await overtakingBranch.Commit();
        var id = Guid.NewGuid();
        await stale.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        await stale.Commit();

        Assert.True(
            await memory.Entity<IBlob<Poster>>(id)
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_ReturnsNotFound_WhenTheCommitFailed(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps(), new WriteRefusingStore<Comment>());
        var id = Guid.NewGuid();
        var failingBranch = memory.Branches()
            .Branch();
        await failingBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        await failingBranch.Save(
            new Comment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "refused", DateTime.UnixEpoch)
        );
        await Record.ExceptionAsync(failingBranch.Commit);

        Assert.True(
            await memory.Entity<IBlob<Poster>>(id)
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_IsStale_WhenABlobItReadChangedSince(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await seedingBranch.Commit();
        var stale = memory.Branches()
            .Branch();
        await stale.Entity<IBlob<Poster>>(id);
        var overtakingBranch = memory.Branches()
            .Branch();
        await overtakingBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Day"),
                new GivenContent(
                    new MemoryStream([2])
                )
            )
        );
        await overtakingBranch.Commit();
        await stale.Save(
            new Concert(Guid.NewGuid(), "Gig", id)
        );

        Assert.True(
            await stale.Commit()
                .Match(_ => false, stale => true)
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
        await branch.Save<IBlob<Poster>>(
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
            await memory.Entity<IBlob<Poster>>(poster)
                .Match(blob => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_FindsNeitherEntityNorBlob_WhenTheirCommitWentStale(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(user);
        await seedingBranch.Commit();
        var stale = memory.Branches()
            .Branch();
        await stale.Entity<User>(user.UserId);
        var overtakingBranch = memory.Branches()
            .Branch();
        await overtakingBranch.Save(user with { Username = "Ralph" });
        await overtakingBranch.Commit();
        var concert = new Concert(Guid.NewGuid(), "Gig", Guid.NewGuid());
        await stale.Save(concert);
        await stale.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(concert.PosterId, "Gig"),
                new GivenContent(
                    new MemoryStream([1, 2])
                )
            )
        );
        await stale.Commit();
        var entity = await memory.Entity<Concert>(concert.ConcertId)
            .Match(concert => true, _ => false);

        Assert.Equal(
            (false, false),
            (
                entity,
                await memory.Entity<IBlob<Poster>>(concert.PosterId)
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
            .Branches()
            .Branch()
            .Save<IBlob<Poster>>(
                new AsBlob<Poster>(
                    new Poster(Guid.NewGuid(), "Night"),
                    new GivenContent(
                        new ReadSizeNotingStream(new byte[1_000_000], askedCounts)
                    )
                )
            );

        Assert.InRange(askedCounts.Max(), 1, 81920);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public void Entities_Matching_IsRefused_OnBlobs(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());

        Assert.Throws<InvalidOperationException>(() =>
            memory.Matching<IBlob<Poster>>(blob => blob.Details().Title == "Night")
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public void BranchRecall_Matching_IsRefused_OnBlobs(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());

        Assert.Throws<InvalidOperationException>(() =>
            memory.Branches()
                .Branch()
                .Matching<IBlob<Poster>>(blob => blob.Details().Title == "Night")
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_FindsTheBlob_WhenTheEntityReferringToItWasDeleted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var concert = new Concert(Guid.NewGuid(), "Gig", Guid.NewGuid());
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(concert);
        await seedingBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(concert.PosterId, "Gig"),
                new GivenContent(
                    new MemoryStream([1, 2])
                )
            )
        );
        await seedingBranch.Commit();
        var deletingBranch = memory.Branches()
            .Branch();
        await deletingBranch.Delete<Concert>(concert.ConcertId);
        await deletingBranch.Commit();

        Assert.True(
            await memory.Entity<IBlob<Poster>>(concert.PosterId)
                .Match(blob => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_ReturnsNotFound_WhenTheBlobWasDeleted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1, 2])
                )
            )
        );
        await seedingBranch.Commit();
        var deletingBranch = memory.Branches()
            .Branch();
        await deletingBranch.Delete<IBlob<Poster>>(id);
        await deletingBranch.Commit();

        Assert.True(
            await memory.Entity<IBlob<Poster>>(id)
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task ScopedRecall_Entity_ReturnsNotFound_ForABlobTheScopeOfItsDetailsExcludes(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save<IBlob<Scan>>(
            new AsBlob<Scan>(
                new Scan(id, Guid.NewGuid()),
                new GivenContent(
                    new MemoryStream([1, 2])
                )
            )
        );
        await seedingBranch.Commit();

        Assert.True(
            await new ScopedMemory(
                memory,
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new OwnerScope<Scan>(scan => scan.OwnerId, Guid.NewGuid())
                    )
            ).Entity<IBlob<Scan>>(id)
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task ScopedRecall_Entity_FindsABlobNoScopeCovers(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1, 2])
                )
            )
        );
        await seedingBranch.Commit();

        Assert.True(
            await new ScopedMemory(
                memory,
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new OwnerScope<Scan>(scan => scan.OwnerId, Guid.NewGuid())
                    )
            ).Entity<IBlob<Poster>>(id)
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
            new WriteAndRemovalNotingContents(given, writtenLocations, [])
        ).Branches()
            .Branch();
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(Guid.NewGuid(), "Night"),
                new GivenContent(
                    new MemoryStream([4, 5, 6])
                )
            )
        );
        await branch.Commit();
        await using var kept = await given.Stream(writtenLocations.Single());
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
            new WriteAndRemovalNotingContents(new RamContents(), writtenLocations, removed)
        );
        var savingBranch = memory.Branches()
            .Branch();
        foreach (var id in ids)
            await savingBranch.Save<IBlob<Poster>>(
                new AsBlob<Poster>(
                    new Poster(id, "Night"),
                    new GivenContent(
                        new MemoryStream([1])
                    )
                )
            );
        await savingBranch.Commit();
        var replacingBranch = memory.Branches()
            .Branch();
        foreach (var id in ids)
            await replacingBranch.Save<IBlob<Poster>>(
                new AsBlob<Poster>(
                    new Poster(id, "Night"),
                    new GivenContent(
                        new MemoryStream([2])
                    )
                )
            );
        await replacingBranch.Commit();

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
            new WriteAndRemovalNotingContents(new RamContents(), writtenLocations, removed)
        );
        var id = Guid.NewGuid();
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await seedingBranch.Commit();
        var replacingBranches = new List<IBranch>();
        for (var number = 0; number < 16; number++)
        {
            var branch = memory.Branches()
                .Branch();
            await branch.Save<IBlob<Poster>>(
                new AsBlob<Poster>(
                    new Poster(id, "Day"),
                    new GivenContent(
                        new MemoryStream([2])
                    )
                )
            );
            replacingBranches.Add(branch);
        }
        await Task.WhenAll(
            replacingBranches.Select(branch => Task.Run(branch.Commit))
        );

        Assert.Single(
            writtenLocations.Except(removed)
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
        var lateBranch = memory.Branches()
            .Branch();
        await lateBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        var overtakingBranch = memory.Branches()
            .Branch();
        await overtakingBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([2])
                )
            )
        );
        await overtakingBranch.Commit();

        Assert.True(
            await lateBranch.Commit()
                .Match(_ => false, stale => true)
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
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await seedingBranch.Commit();
        var lateBranch = memory.Branches()
            .Branch();
        await lateBranch.Delete<IBlob<Poster>>(id);
        var overtakingBranch = memory.Branches()
            .Branch();
        await overtakingBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([2])
                )
            )
        );
        await overtakingBranch.Commit();

        Assert.True(
            await lateBranch.Commit()
                .Match(_ => false, stale => true)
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
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        await seedingBranch.Commit();
        var branch = memory.Branches()
            .Branch();
        await Record.ExceptionAsync(() =>
            branch.Save<IBlob<Poster>>(
                new AsBlob<Poster>(
                    new Poster(id, "Day"),
                    new StoredContent(new RamContents(), Guid.NewGuid())
                )
            )
        );
        await branch.Commit();
        var blob = await memory.Entity<IBlob<Poster>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var stream = await blob.Stream();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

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
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        await Record.ExceptionAsync(branch.Commit);
        var blob = await memory.Entity<IBlob<Poster>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var stream = await blob.Stream();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_RemovesTheStagedRawData_WhenTheCommitWentStale(IFreshMemories memories)
    {
        var writtenLocations = new List<Guid>();
        var removed = new List<Guid>();
        var memory = memories.Memory(
            new EmptyWarps(),
            new WriteAndRemovalNotingContents(new RamContents(), writtenLocations, removed)
        );
        var user = new User(Guid.NewGuid(), "Ada");
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(user);
        await seedingBranch.Commit();
        var stale = memory.Branches()
            .Branch();
        await stale.Entity<User>(user.UserId);
        var overtakingBranch = memory.Branches()
            .Branch();
        await overtakingBranch.Save(user with { Username = "Ralph" });
        await overtakingBranch.Commit();
        await stale.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(Guid.NewGuid(), "Night"),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        await stale.Commit();

        Assert.Equal(writtenLocations, removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_RemovesTheStagedRawData_WhenTheCommitFailed(IFreshMemories memories)
    {
        var writtenLocations = new List<Guid>();
        var removed = new List<Guid>();
        var failingBranch = new BlobMemory<Poster>(
            new WriteAndRemovalNotingContents(new RamContents(), writtenLocations, removed),
            new AsIdentity<Poster>(poster => poster.PosterId),
            memories.Memory(new EmptyWarps(), new WriteRefusingStore<Comment>())
        ).Branches()
            .Branch();
        await failingBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(Guid.NewGuid(), "Night"),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        await failingBranch.Save(
            new Comment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "refused", DateTime.UnixEpoch)
        );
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
            new WriteAndRemovalNotingContents(new RamContents(), writtenLocations, removed)
        );
        var id = Guid.NewGuid();
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await seedingBranch.Commit();
        var replacingBranch = memory.Branches()
            .Branch();
        await replacingBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Day"),
                new GivenContent(
                    new MemoryStream([2])
                )
            )
        );
        await replacingBranch.Commit();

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
            new WriteAndRemovalNotingContents(new RamContents(), writtenLocations, removed)
        );
        var id = Guid.NewGuid();
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await seedingBranch.Commit();
        var deletingBranch = memory.Branches()
            .Branch();
        await deletingBranch.Delete<IBlob<Poster>>(id);
        await deletingBranch.Commit();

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
            new WriteAndRemovalNotingContents(new RamContents(), writtenLocations, removed)
        ).Branches()
            .Branch();
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Day"),
                new GivenContent(
                    new MemoryStream([2])
                )
            )
        );
        await branch.Commit();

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
            new WriteAndRemovalNotingContents(new RamContents(), writtenLocations, removed)
        ).Branches()
            .Branch();
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await branch.Delete<IBlob<Poster>>(id);
        await branch.Commit();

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
            new WriteAndRemovalNotingContents(new RamContents(), writtenLocations, removed)
        );
        var id = Guid.NewGuid();
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await seedingBranch.Commit();
        var stale = memory.Branches()
            .Branch();
        await stale.Entity<IBlob<Poster>>(id);
        await stale.Delete<IBlob<Poster>>(id);
        var overtakingBranch = memory.Branches()
            .Branch();
        await overtakingBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Day"),
                new GivenContent(
                    new MemoryStream([2])
                )
            )
        );
        await overtakingBranch.Commit();
        await stale.Commit();

        Assert.Equal([writtenLocations[0]], removed);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_NamesTheBlob_AmongWhatItWrote(IFreshMemories memories)
    {
        var id = Guid.NewGuid();
        var branch = memories.Memory(new EmptyWarps())
            .Branches()
            .Branch();
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_NamesTheBlob_ItsReadHasMovedOf(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await seedingBranch.Commit();
        var stale = memory.Branches()
            .Branch();
        await stale.Entity<IBlob<Poster>>(id);
        await stale.Save(
            new Concert(Guid.NewGuid(), "Gig", id)
        );
        var overtakingBranch = memory.Branches()
            .Branch();
        await overtakingBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Day"),
                new GivenContent(
                    new MemoryStream([2])
                )
            )
        );
        await overtakingBranch.Commit();

        Assert.Equal(
            [
                new Changed(typeof(IBlob<Poster>), id)
            ],
            await stale.Commit()
                .Match(_ => [], outcome => outcome.Changes)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Projection_FindsEveryBlob_ThroughTheRecallItIsHanded(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await branch.Save<IBlob<Scan>>(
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
                    await recall.Entity<IBlob<Poster>>(id)
                        .Match(blob => true, _ => false)
                    && await recall.Entity<IBlob<Scan>>(id)
                        .Match(blob => true, _ => false)
                )
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task BranchProjection_FindsABlob_BeforeTheCommit(IFreshMemories memories)
    {
        var id = Guid.NewGuid();
        var branch = memories.Memory(new EmptyWarps())
            .Branches()
            .Branch();
        await branch.Save<IBlob<Poster>>(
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
                    await recall.Entity<IBlob<Poster>>(id)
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
            new FirstRemovalFailingContents(
                new RamContents()
            )
        );
        var id = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save<IBlob<Scan>>(
            new AsBlob<Scan>(
                new Scan(id, Guid.NewGuid()),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        // The second save replaces the raw data of the first, which the commit then removes.
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([4])
                )
            )
        );
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Day"),
                new GivenContent(
                    new MemoryStream([5])
                )
            )
        );
        await Record.ExceptionAsync(branch.Commit);
        var blob = await memory.Entity<IBlob<Scan>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var stream = await blob.Stream();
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
            new FirstRemovalFailingContents(
                new RamContents()
            )
        ).Branches()
            .Branch();
        await branch.Save<IBlob<Scan>>(
            new AsBlob<Scan>(
                new Scan(id, Guid.NewGuid()),
                new GivenContent(
                    new MemoryStream([1, 2, 3])
                )
            )
        );
        // The second save replaces the raw data of the first, which the commit then removes.
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream([4])
                )
            )
        );
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Day"),
                new GivenContent(
                    new MemoryStream([5])
                )
            )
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
        var branch = memory.Branches()
            .Branch();
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(
                    new MemoryStream(new byte[1_000_000])
                )
            )
        );
        await branch.Commit();
        var blob = await memory.Entity<IBlob<Poster>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var stream = await blob.Stream();
        await stream.ReadExactlyAsync(new byte[16]);

        Assert.InRange(askedCounts.Sum(), 16, 81920);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task ScopeBranch_Save_Throws_ForABlobTheScopeOfItsDetailsForbidsWriting(IFreshMemories memories)
    {
        var branch =
            new ScopedMemory(
                memories.Memory(new EmptyWarps()),
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new OwnerScope<Scan>(scan => scan.OwnerId, Guid.NewGuid())
                    )
            ).Branches()
                .Branch();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await branch.Save<IBlob<Scan>>(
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
    public async Task ScopeBranch_Delete_Throws_ForABlobTheScopeOfItsDetailsForbidsDeleting(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save<IBlob<Scan>>(
            new AsBlob<Scan>(
                new Scan(id, Guid.NewGuid()),
                new GivenContent(
                    new MemoryStream([1, 2])
                )
            )
        );
        await seedingBranch.Commit();
        var branch =
            new ScopedMemory(
                memory,
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new OwnerScope<Scan>(scan => scan.OwnerId, Guid.NewGuid())
                    )
            ).Branches()
                .Branch();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () => await branch.Delete<IBlob<Scan>>(id));
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Blob_Stream_Throws_WhenACommitReplacedItsDetailsSinceItWasRead(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await Commit(
            memory,
            new Poster(id, "Night"),
            [1, 2, 3]
        );
        var blob = await memory.Entity<IBlob<Poster>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await Commit(
            memory,
            new Poster(id, "Day"),
            [4, 5, 6]
        );

        Assert.Contains(
            "Read the blob again",
            (await Assert.ThrowsAsync<InvalidOperationException>(blob.Stream)).Message
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Blob_Stream_GivesTheLaterBytes_WhenACommitReplacedOnlyItsRawDataSinceItWasRead(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await Commit(
            memory,
            new Poster(id, "Night"),
            [1, 2, 3]
        );
        var blob = await memory.Entity<IBlob<Poster>>(id)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await Commit(
            memory,
            new Poster(id, "Night"),
            [4, 5, 6]
        );
        await using var stream = await blob.Stream();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal([4, 5, 6], copy.ToArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task ScopedRecall_Matching_FindsTheDetailsOfTheBlobsTheScopeIncludes(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var owner = Guid.NewGuid();
        var owned = new Scan(Guid.NewGuid(), owner);
        var branch = memory.Branches()
            .Branch();
        foreach (var scan in new[] { owned, new Scan(Guid.NewGuid(), Guid.NewGuid()) })
            await branch.Save(
                new AsBlob<Scan>(
                    scan,
                    new GivenContent(
                        new MemoryStream([1])
                    )
                )
            );
        await branch.Commit();

        Assert.Equal(
            [owned],
            await new ScopedMemory(
                memory,
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new OwnerScope<Scan>(scan => scan.OwnerId, owner)
                    )
            ).Matching<Scan>(scan => scan.ScanId != Guid.Empty)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Memory_KeepsSeveralBlobs_OfOneEntity(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var concert = Guid.NewGuid();
        await Commit(
            memory,
            new Recording(Guid.NewGuid(), concert, DateTime.UnixEpoch, 60m, ["Ada"]),
            [1]
        );
        await Commit(
            memory,
            new Recording(Guid.NewGuid(), concert, DateTime.UnixEpoch, 90m, ["Ada"]),
            [2]
        );
        var raw = new List<byte>();
        await foreach (var recording in memory.Matching<Recording>(recording => recording.ConcertId == concert))
            raw.AddRange(
                await Streamed(
                    await memory.Entity<IBlob<Recording>>(recording.RecordingId)
                        .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
                )
            );

        Assert.Equal(
            new byte[] { 1, 2 },
            raw.Order()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Blob_Stream_GivesItsBytes_ForDetailsHoldingATimeADecimalAndAnArray(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await Commit(
            memory,
            new Recording(id, Guid.NewGuid(), DateTime.UtcNow, 61.50m, ["Ada", "Grace"]),
            [7, 8]
        );

        Assert.Equal(
            [7, 8],
            await Streamed(
                await memory.Entity<IBlob<Recording>>(id)
                    .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Blob_Stream_GivesItsBytes_AfterItsDetailsAloneWereSaved(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await Commit(
            memory,
            new Poster(id, "Night"),
            [1, 2, 3]
        );
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Poster(id, "Day")
        );
        await branch.Commit();

        Assert.Equal(
            [1, 2, 3],
            await Streamed(
                await memory.Entity<IBlob<Poster>>(id)
                    .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Save_Throws_ForDetailsWithoutABlob(IFreshMemories memories)
    {
        var branch = memories.Memory(new EmptyWarps())
            .Branches()
            .Branch();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            branch.Save(
                new Poster(Guid.NewGuid(), "Night")
            )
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
            new WriteAndRemovalNotingContents(new RamContents(), writtenLocations, removed)
        );
        var id = Guid.NewGuid();
        await Commit(
            memory,
            new Poster(id, "Night"),
            [1]
        );
        var branch = memory.Branches()
            .Branch();
        await branch.Delete<Poster>(id);
        await branch.Commit();

        Assert.Equal(writtenLocations, removed);
    }

    [Fact]
    public void ScopesWith_Scope_KeepsTheRuleGivenForBlobs_OverTheRuleOfTheirDetails()
    {
        var blobs = new OwnerScope<IBlob<Scan>>(blob => blob.Details().OwnerId, Guid.NewGuid());

        Assert.Same(
            blobs,
            new EmptyScopes()
                .With(blobs)
                .With(
                    new OwnerScope<Scan>(scan => scan.OwnerId, Guid.NewGuid())
                ).Scope<IBlob<Scan>>()
                .Match(scope => scope, _ => throw new InvalidOperationException("None"))
        );
    }

    /// <summary>The bytes the given blob streams.</summary>
    private static async Task<byte[]> Streamed<TDetails>(IBlob<TDetails> blob)
    {
        await using var stream = await blob.Stream();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        return copy.ToArray();
    }

    /// <summary>Commits a blob of the given details and raw data.</summary>
    private static async Task Commit<TDetails>(IMemory memory, TDetails details, byte[] raw)
    {
        var branch = memory.Branches()
            .Branch();
        await branch.Save<IBlob<TDetails>>(
            new AsBlob<TDetails>(
                details,
                new GivenContent(
                    new MemoryStream(raw)
                )
            )
        );
        await branch.Commit();
    }
}
