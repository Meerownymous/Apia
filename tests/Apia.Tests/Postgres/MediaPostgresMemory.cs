using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Test.Shared.Databases;
using Apia.Tests.Entities;

namespace Apia.Tests.Postgres;

/// <summary>A memory on the server with media, photos and clips in one table.</summary>
// Marten calls this a document hierarchy.
public sealed class MediaPostgresMemory(IServer server)
    : MemoryEnvelope(
        new ExamplePostgresMemory(
            new ExampleDocumentStore(
                server,
                options =>
                    options.Schema.For<Medium>()
                        .Identity(medium => medium.MediumId)
                        .AddSubClass<Photo>()
                        .AddSubClass<Clip>()
            ),
            new JoinedBlueprint(
                new EntityBlueprint<Medium>(medium => medium.MediumId),
                new EntityBlueprint<Photo>(photo => photo.MediumId),
                new EntityBlueprint<Clip>(clip => clip.MediumId)
            )
        )
    );
