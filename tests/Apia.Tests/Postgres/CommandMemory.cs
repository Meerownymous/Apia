using Apia.Memory;
using Apia.Test.Shared.Databases;
using Apia.Tests.Counting;

namespace Apia.Tests.Postgres;

/// <summary>Memory in a new schema of the server that notes each command it sends.</summary>
public sealed class CommandMemory(IServer server, List<string> commands)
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
