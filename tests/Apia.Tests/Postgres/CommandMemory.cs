using Apia.Memory;
using Apia.Test.Shared.Databases;
using Apia.Tests.Counting;

namespace Apia.Tests.Postgres;

/// <summary>A memory in a fresh schema of the server, noting each command it sends.</summary>
public sealed class CommandNotingMemory(IServer server, List<string> commands)
    : MemoryEnvelope(() =>
        new DeterminismVerifyingMemory(
            new ExamplePostgresMemory(
                new ExampleDocumentStore(
                    server.ConnectionString(),
                    $"apia_{Guid.NewGuid():N}",
                    options =>
                        options.Logger(
                            new RoundTripNotingLogger(commands)
                        )
                )
            )
        )
    );
