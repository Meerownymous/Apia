using Apia.File;
using Apia.Memory;
using Apia.Postgres;
using Apia.Query;
using Apia.Ram;
using Xunit;

namespace Apia.Tests.Backend;

/// <summary>Every backend as a storage with nothing in it, an unreachable one included so it is named.</summary>
public sealed class Storages : TheoryData<IStorage>
{
    public Storages()
        : this(new EmptyWarps())
    {
    }

    public Storages(IWarps warps)
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Add(
            new RamStorage(warps)
        );
        Add(
            new FileStorage(
                Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
                warps
            )
        );
        Add(
            connection.Length == 0
                ? new UnreachableStorage(
                    "APIA_POSTGRES_CONNECTION is not set, so no database was available to run against"
                )
                : new PostgresStorage(
                    $"{connection};Maximum Pool Size=4;Connection Idle Lifetime=1;Connection Pruning Interval=1",
                    $"apia_{Guid.NewGuid():N}",
                    warps
                )
        );
    }
}
