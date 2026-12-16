using Apia.Memory.Store;

namespace Apia.Tests.Backend;

/// <summary>Memories in Postgres at the given connection, their posts seldom written.</summary>
public sealed class RememberedPostPostgresMemories(string connection) : FreshMemoriesEnvelope(
    new FreshPostgresMemories(
        connection,
        [new SeldomWrittenFeature()]
    )
);
