using Apia.Memory;
using Xunit;

namespace ResourcePlanning.Tests.Backend;

/// <summary>Fresh memories out of reach: asked for one, they throw a SkipException naming the reason.</summary>
public sealed class UnreachableFreshMemories(string reason)
    : FreshMemoriesEnvelope(() =>
        throw new SkipException($"Postgres was not exercised: {reason}")
    );
