using Apia.Identity;
using Apia.Memory.Blobs;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.Blobs;

/// <summary>A memory that keeps blobs as well.</summary>
public sealed class BlobMemoryTests
{
    [Fact]
    public void Recall_IsMadeOnce()
    {
        var memory = new BlobMemory<Poster>(
            new RamContents(),
            new AsIdentity<Poster>(poster => poster.PosterId),
            new RamMemory(new ExampleBlueprint())
        );

        Assert.Same(memory.Recall(), memory.Recall());
    }

    [Fact]
    public void Recall_IsMadeOnce_ForABranch()
    {
        var branch = new BlobMemory<Poster>(
            new RamContents(),
            new AsIdentity<Poster>(poster => poster.PosterId),
            new RamMemory(new ExampleBlueprint())
        ).NewBranch();

        Assert.Same(branch.Recall(), branch.Recall());
    }
}
