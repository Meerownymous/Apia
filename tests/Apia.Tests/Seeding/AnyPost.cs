using Apia.Test.Shared.Seeding;
using Apia.Tests.Entities;

namespace Apia.Tests.Seeding;

/// <summary>A post of nobody in particular, another one each time it is staged.</summary>
public sealed class AnyPost()
    : PlantableEnvelope(branch =>
        branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "a post", 0, DateTime.UnixEpoch)
        )
    );
