using Apia.File;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Ram;
using Apia.Test.Shared.Backends;
using Apia.Tests.Entities;
using Apia.Tests.Identity;

namespace Apia.Tests.Backend;

/// <summary>Fresh memories of albums over every backend, which allow unwarped filtering.</summary>
public sealed class AlbumFilteringMemoriesBundle()
    : FreshMemoriesBundleEnvelope(
        () => new RamMemory(Blueprint()),
        directory => new FileMemory(directory, Blueprint()),
        (connection, schema) => new PostgresMemory(connection, schema, Blueprint())
    )
{
    /// <summary>The blueprint of albums that allows unwarped filtering.</summary>
    private static EntityBlueprint<Album> Blueprint() =>
        new EntityBlueprint<Album>(new AlbumIdentity())
            .AllowingUnwarpedFiltering();
}
