using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Marten;
using Xunit;

namespace Apia.Tests.Postgres;

public sealed class WriteForbiddingPostgresStoresTests
{
    [Fact]
    public async Task Store_Write_IsRefused()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new WriteForbiddingPostgresStores(
                DocumentStore.For("Host=localhost")
                    .LightweightSession(),
                new ExampleIdentities(),
                new EmptyChangeStagingStores<IDocumentSession>()
            ).Store<Post>()
                .Write(
                    [],
                    [],
                    new Reads(new Dictionary<Guid, Guid>(), [])
                )
        );
    }
}
