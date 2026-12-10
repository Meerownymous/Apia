using Apia.Memory;
using Xunit;

namespace Timelines.Tests.Backend;

/// <summary>Postgres out of reach: asked for a memory, it throws a SkipException naming the reason.</summary>
public sealed class UnreachableFreshMemories(string reason)
    : FreshMemoriesEnvelope(() =>
        throw new SkipException($"Postgres was not exercised: {reason}")
    );
