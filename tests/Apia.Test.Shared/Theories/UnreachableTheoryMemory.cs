using Xunit;

namespace Apia.Test.Shared.Theories;

/// <summary>A theory memory whose backend is out of reach, which skips every theory that asks it for a memory.</summary>
public sealed class UnreachableTheoryMemory(string reason)
    : TheoryMemoryEnvelope(_ =>
        throw new SkipException($"Postgres was not exercised: {reason}")
    );
