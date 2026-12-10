using Apia.Identity;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprints;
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
            )
                .Of(user)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Memory_KeepsTheRawDataOfEachType_InTheContentsItsFeatureNames(ITheoryMemory backend)
    {
        var posters = new List<Guid>();
        var memory = new JoinedBlueprint(
            new EntityBlueprint<Poster>(
                poster => poster.PosterId,
                new BlobFeature(
                    new WriteAndRemovalNotingContents(new RamContents(), posters, [])
                )
            ),
            new EntityBlueprint<Scan>(
                scan => scan.ScanId,
                new BlobFeature(new RamContents())
            )
        )
            .In(backend);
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
    public async Task Memory_FindsABlob_UnderTheIdAHandWrittenIdentityDerives(ITheoryMemory backend)
    {
        var memory = new EntityBlueprint<Poster>(
            new AsIdentity<Poster>(poster => poster.PosterId),
            new BlobFeature(new RamContents())
        )
            .In(backend);
        var night = new Poster(Guid.NewGuid(), "Night");
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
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
            await memory.Entity<AsBlob<Poster>>(night.PosterId)
                .Match(found => found.Details(), _ => throw new InvalidOperationException("NotFound"))
        );
    }
}
