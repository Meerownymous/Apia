using Apia.Test.Shared.Planting;
using Apia.Tests.Entities;

namespace Apia.Tests.Planting;

/// <summary>Two new posts of one author.</summary>
public sealed class PostPair(Guid authorId)
    : PlantableEnvelope(() =>
        new PlantableEntities<Post>(
            new Post(Guid.NewGuid(), authorId, "first", 0, DateTime.UnixEpoch),
            new Post(Guid.NewGuid(), authorId, "second", 0, DateTime.UnixEpoch)
        )
    );
