using Apia.Test.Shared.Backends;
using SocialNetwork.Backend;

namespace SocialNetwork.Tests.Backend;

/// <summary>Fresh memories of the social network on every backend.</summary>
public sealed class FreshMemoriesBundle()
    : FreshMemoriesBundleEnvelope(
        () => new RamSocialNetworkMemory(),
        directory => new FileSocialNetworkMemory(directory),
        (connection, schema) => new PostgresSocialNetworkMemory(connection, schema)
    );
