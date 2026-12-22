using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Tests.Entities;
using Marten;

namespace Apia.Tests.Postgres;

/// <summary>A memory over the Marten store that keeps posts, comments, media, photos and clips.</summary>
public sealed class MediaPostgresMemory(IDocumentStore documents)
    : MemoryEnvelope(
        new PostgresMemory(
            documents,
            new EmptyWarps(),
            new ProcessGuard(
                new SemaphoreSlim(4, 4)
            ),
            new EntityBlueprint<Post>(post => post.PostId),
            new EntityBlueprint<Comment>(comment => comment.CommentId),
            new EntityBlueprint<Medium>(medium => medium.MediumId),
            new EntityBlueprint<Photo>(photo => photo.MediumId),
            new EntityBlueprint<Clip>(clip => clip.MediumId)
        )
    );
