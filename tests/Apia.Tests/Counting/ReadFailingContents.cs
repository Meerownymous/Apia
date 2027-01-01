using Apia.Memory.Blobs;

namespace Apia.Tests.Counting;

/// <summary>Contents that fail to read.</summary>
public sealed class ReadFailingContents(IContents inner)
    : ContentsEnvelope(
        inner.Write,
        _ => throw new InvalidOperationException("The contents are out of reach."),
        inner.Remove
    );
