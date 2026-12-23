using Apia.Identity;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Store;
using Apia.Ram;
using Apia.Test.Shared.Theories;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Identity;

/// <summary>What a blueprint says about its entities.</summary>
public sealed class EntityBlueprintTests
{
    [Fact]
    public void Identity_ReadsTheIdFromTheListedMember()
    {
        var user = new User(Guid.NewGuid(), "Ada");

        Assert.Equal(
            user.UserId,
            new IdVerifyingIdentity<User>(
                new EntityBlueprint<User>(each => each.UserId)
                    .Identities()
            ).Of(user)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Memory_KeepsTheRawDataOfEachBlob_InTheContentsItsFeatureNames(ITheoryMemory backend)
    {
        var posters = new List<Guid>();
        var branch = new JoinedBlueprint(
            new EntityBlueprint<Poster>(
                poster => poster.PosterId,
                new BlobFeature(
                    new RWChangeNotingContents(new RamContents(), posters, [])
                )
            ),
            new EntityBlueprint<Scan>(
                scan => scan.ScanId,
                new BlobFeature(new RamContents())
            )
        ).In(backend)
            .NewBranch();
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(Guid.NewGuid(), "Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await branch.Save<IBlob<Scan>>(
            new AsBlob<Scan>(
                new Scan(Guid.NewGuid(), Guid.NewGuid()),
                new GivenContent(
                    new MemoryStream([2])
                )
            )
        );
        await branch.Commit();

        Assert.Single(posters);
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Memory_KeepsTheRawDataOfABlob_InTheContentsItsSmartNames(ITheoryMemory backend)
    {
        var posters = new List<Guid>();
        var branch = new EntityBlueprint<Poster>(poster => poster.PosterId)
            .WithBlobs(
                new RWChangeNotingContents(new RamContents(), posters, [])
            ).In(backend)
            .NewBranch();
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(Guid.NewGuid(), "Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await branch.Commit();

        Assert.Single(posters);
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Memory_ReadsAllPostsOnce_WhenTheirBlueprintIsSeldomWritten(ITheoryMemory backend)
    {
        var allReads = new List<Type>();
        var memory = new EntityBlueprint<Post>(
            post => post.PostId,
            new AllReadNotingFeature(allReads)
        ).SeldomWritten()
            .In(backend);
        await memory.Commit(
            branch =>
                branch.Save(
                    new Post(Guid.NewGuid(), Guid.NewGuid(), "a post", 0, DateTime.UnixEpoch)
                )
        );
        allReads.Clear();
        foreach (var _ in Enumerable.Range(0, 3))
            await memory.Entities<Post>()
                .All()
                .ToListAsync();

        Assert.Single(allReads);
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Memory_ImprintsTheStoreOfAnEntityOnce_WhenReadManyTimes(ITheoryMemory backend)
    {
        var notedReads = new List<ICountedReads>();
        var memory = new EntityBlueprint<Post>(
            post => post.PostId,
            new CountedReadsNotingFeature(notedReads)
        ).In(backend);
        foreach (var _ in Enumerable.Range(0, 3))
            await memory.Entities<Post>()
                .Entity(Guid.NewGuid());

        Assert.Single(notedReads);
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Memory_LeavesAFeatureAlone_WhenAnotherEntityIsRead(ITheoryMemory backend)
    {
        var notedReads = new List<ICountedReads>();
        await new JoinedBlueprint(
            new EntityBlueprint<Post>(
                post => post.PostId,
                new CountedReadsNotingFeature(notedReads)
            ),
            new EntityBlueprint<User>(user => user.UserId)
        ).In(backend)
            .Entities<User>()
            .Entity(Guid.NewGuid());

        Assert.Empty(notedReads);
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Memory_RemembersThroughTheFeaturesOfTheBlueprintAhead(ITheoryMemory backend)
    {
        var allReads = new List<Type>();
        var memory = new JoinedBlueprint(
            new EntityBlueprint<Post>(
                post => post.PostId,
                new AllReadNotingFeature(allReads)
            ),
            new EntityBlueprint<Post>(
                post => post.PostId,
                new SeldomWrittenFeature()
            )
        ).In(backend);
        foreach (var _ in Enumerable.Range(0, 3))
            await memory.Entities<Post>()
                .All()
                .ToListAsync();

        Assert.Single(allReads);
    }

    [SkippableTheory]
    [ClassData(typeof(MemberlessIdentityMemoryBundle))]
    public async Task Memory_FindsABlob_UnderTheIdAHandWrittenIdentityDerives(ITheoryMemory backend)
    {
        var memory = new EntityBlueprint<Poster>(
            new AsIdentity<Poster>(poster => poster.PosterId),
            new BlobFeature()
        ).In(backend);
        var night = new Poster(Guid.NewGuid(), "Night");
        var branch = memory.NewBranch();
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                night,
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await branch.Commit();

        Assert.Equal(
            night,
            await memory.Entities<IBlob<Poster>>()
                .Entity(night.PosterId)
                .Match(found => found.Details(), _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Memory_KeepsTheRawDataOfABlob_WhereItsSmartNamesNoContents(ITheoryMemory backend)
    {
        var memory = new EntityBlueprint<Poster>(poster => poster.PosterId)
            .WithBlobs()
            .In(backend);
        var night = new Poster(Guid.NewGuid(), "Night");
        await memory.CommitOrThrow(
            branch =>
                branch.Save<IBlob<Poster>>(
                    new AsBlob<Poster>(
                        night,
                        new GivenContent(
                            new MemoryStream([1])
                        )
                    )
                )
        );
        var blob = await memory.Entities<IBlob<Poster>>()
            .Entity(night.PosterId)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var stream = await blob.Stream();

        Assert.Equal(1, stream.ReadByte());
    }

    [SkippableTheory]
    [ClassData(typeof(DurableTheoryMemoryBundle))]
    public async Task Memory_HoldsTheRawData_ThatAnEarlierMemoryAtItsLocationCommitted(ITheoryMemory backend)
    {
        var blueprint = new EntityBlueprint<Poster>(
            poster => poster.PosterId,
            new BlobFeature()
        );
        var night = new Poster(Guid.NewGuid(), "Night");
        await blueprint.In(backend)
            .CommitOrThrow(
                branch =>
                    branch.Save<IBlob<Poster>>(
                        new AsBlob<Poster>(
                            night,
                            new GivenContent(
                                new MemoryStream([1])
                            )
                        )
                    )
            );
        var blob = await blueprint.In(backend)
            .Entities<IBlob<Poster>>()
            .Entity(night.PosterId)
            .Match(found => found, _ => throw new InvalidOperationException("NotFound"));
        await using var stream = await blob.Stream();

        Assert.Equal(1, stream.ReadByte());
    }
}
