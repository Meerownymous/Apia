using Apia.Memory;
using Apia.Test.Shared.Databases;
using Apia.Tests.Counting;

namespace Apia.Tests.Postgres;

/// <summary>A memory in a new schema of the server, which notes each command that it sends.</summary>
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
