using Apia.Identity;
using Apia.Memory.Blobs;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared.Theories;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Planting;
using Apia.Tests.Storing;
using Xunit;

namespace Apia.Tests.Contract;

public sealed class BlobEntitiesTests
{
    [Fact]
    public async Task Entity_GivesNoBlob_BeforeItsLocationIsRead()
    {
        var memory = new FreshRamMemories()
            .Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new PlantableBlob<Poster>(new Poster(id, "Night"), [1, 2, 3])
            .Plant(memory);
        var gate = new TaskCompletionSource();
        var blob = new BlobEntities<Poster>(
            new AsIdentity<Poster>(poster => poster.PosterId),
            memory.Entities<Poster>(),
            new GatedEntities<BlobLocation<Poster>>(
                gate.Task,
                memory.Entities<BlobLocation<Poster>>()
            ),
            memory.Entities<BlobPiece<Poster>>(),
            memory.Entities<BlobPiece<Poster>>(),
            new RamContents()
        ).Entity(id);
        var firstDone = await Task.WhenAny(
            blob,
            Task.Delay(300)
        );
        gate.SetResult();
        await blob;

        Assert.NotSame(blob, firstDone);
    }
}
