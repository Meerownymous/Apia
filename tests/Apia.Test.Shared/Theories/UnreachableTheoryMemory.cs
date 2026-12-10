using Xunit;

namespace Apia.Test.Shared.Theories;

/// <summary>A theory memory out of reach: asked for a memory, it throws a SkipException naming the reason.</summary>
public sealed class UnreachableTheoryMemory(string reason)
    : TheoryMemoryEnvelope(_ =>
        throw new SkipException($"Postgres was not exercised: {reason}")
    );
