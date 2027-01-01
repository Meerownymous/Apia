using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Branch;
using Apia.Ram;
using Apia.Test.Shared;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.Blobs;

public sealed class BlobsAsEntitiesTests
{
    [Fact]
    public async Task Blobs_AreThoseOfTheRecall()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var poster = new Poster(Guid.NewGuid(), "Night");
        await AssertMemory.Commits(() => memory.Commit(branch => branch.SaveBlob(poster, new MemoryStream([1]))));

        Assert.Equal(
            "Night",
            await memory.Recall()
                .Blobs<Poster>()
                .EntityOr(poster.PosterId, "No such poster")
                .Match(blob => blob.Details().Title, answer => answer)
        );
    }

    [Fact]
    public async Task Blobs_AreThoseOfTheMemory()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var poster = new Poster(Guid.NewGuid(), "Night");
        await AssertMemory.Commits(() => memory.Commit(branch => branch.SaveBlob(poster, new MemoryStream([1]))));

        Assert.Equal(
            "Night",
            await memory.Blobs<Poster>()
                .EntityOr(poster.PosterId, "No such poster")
                .Match(blob => blob.Details().Title, answer => answer)
        );
    }

    [Fact]
    public async Task Blobs_ContainWhatTheBranchHolds()
    {
        var branch = new RamMemory(new ExampleBlueprint())
            .NewBranch();
        var poster = new Poster(Guid.NewGuid(), "Night");
        await branch.SaveBlob(poster, new MemoryStream([1]));

        Assert.Equal(
            "Night",
            await branch.Blobs<Poster>()
                .EntityOr(poster.PosterId, "No such poster")
                .Match(blob => blob.Details().Title, answer => answer)
        );
    }

    [Fact]
    public async Task Blobs_GiveTheAnswer_WhenThereIsNoBlob() =>
        Assert.Equal(
            "No such poster",
            await new RamMemory(new ExampleBlueprint())
                .Blobs<Poster>()
                .EntityOr(Guid.NewGuid(), "No such poster")
                .Match(blob => blob.Details().Title, answer => answer)
        );
}
