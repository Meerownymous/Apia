using System.Runtime.CompilerServices;
using Apia.Memory.Blobs;

namespace Apia.Tests.Counting;

/// <summary>Contents whose first removal fails.</summary>
public sealed class FirstRemovalFailingContents : ContentsEnvelope
{
    /// <summary>Contents whose first removal is still to come.</summary>
    public FirstRemovalFailingContents(IContents inner) : this(inner, new StrongBox<int>()) { }

    private FirstRemovalFailingContents(IContents inner, StrongBox<int> removals)
        : base(
            inner.Write,
            inner.Stream,
            inner.Upload,
            locations =>
                Interlocked.Increment(ref removals.Value) == 1
                    ? throw new IOException("The contents are out of reach.")
                    : inner.Remove(locations)
        )
    {
    }
}
