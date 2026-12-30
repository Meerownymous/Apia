using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Test.Shared;
using Apia.Test.Shared.Backends;
using Apia.Tests.Entities;
using Apia.Tests.Identity;

namespace Apia.Tests.Backend;

/// <summary>Empty memories of albums that allow unwarped filtering, one for each backend.</summary>
public sealed class AlbumFilteringMemoriesBundle()
    : EnumerableEnvelope<object[]>(
        new FreshMemoriesPerBackend(
            new EntityBlueprint<Album>(new AlbumIdentity())
                .AllowingUnwarpedFiltering()
        )
    );
