using Apia.File;
using Apia.Postgres;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared;
using Apia.Test.Shared.Backends;
using SocialNetwork.Memory;
using SocialNetwork.Memory.Postgres;

namespace SocialNetwork.Tests.Memory;

/// <summary>
/// Fresh memories of the social network on every backend, whose warps verify their answers on Postgres.
/// </summary>
public sealed class FreshMemoriesBundle()
    : EnumerableEnvelope<object[]>(
        new FreshMemoriesPerBackend(
            () => new RamMemory(new SocialNetworkBlueprint()),
            directory =>
                new FileMemory(
                    directory,
                    new SocialNetworkBlueprint()
                ),
            (connection, schema) =>
                new PostgresMemory(
                    connection,
                    schema,
                    documents =>
                        new AnswerVerifyingWarps(
                            new PostgresWarps(documents)
                        ),
                    new SocialNetworkBlueprint()
                )
        )
    );
