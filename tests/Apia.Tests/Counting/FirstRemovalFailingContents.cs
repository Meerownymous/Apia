using System.Runtime.CompilerServices;
using Apia.Memory.Blobs;

namespace Apia.Tests.Counting;

/// <summary>The given contents, whose first removal fails.</summary>
public sealed class FirstRemovalFailingContents : ContentsEnvelope
{
    /// <summary>The given contents, none of which is removed yet.</summary>
    public FirstRemovalFailingContents(IContents inner) : this(inner, new StrongBox<int>()) { }

    private FirstRemovalFailingContents(IContents inner, StrongBox<int> removals)
        : base(
            inner.Write,
            inner.Stream,
            locations =>
                Interlocked.Increment(ref removals.Value) == 1
                    ? throw new IOException("The contents are out of reach.")
                    : inner.Remove(locations)
        )
    {
    }
}
