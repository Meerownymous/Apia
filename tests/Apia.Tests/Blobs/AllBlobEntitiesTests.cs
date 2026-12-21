using Apia.Memory.Blobs;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.Blobs;

/// <summary>All entities of the given recall, and blobs with them.</summary>
public sealed class AllBlobEntitiesTests
{
    [Fact]
    public void New_TakesTheBytesOfItsOwnFieldsAlone()
    {
        var identity = new UserIdentity();
        var contents = new RamContents();
        var recall = new RamMemory(new ExampleBlueprint())
            .NewBranch()
            .Recall();
        // Made once before, so that what the first construction loads is not counted.
        new AllBlobEntities<User>(identity, contents, recall);
        var before = GC.GetAllocatedBytesForCurrentThread();
        new AllBlobEntities<User>(identity, contents, recall);

        // A blob recall makes one for each read: a header of 16 bytes and its three references.
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 40);
    }
}
