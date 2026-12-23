using System.Collections;

namespace Apia.Tests.Identity;

/// <summary>The numbers of some pictures of an album, which prints how many it holds in all.</summary>
// It stands for a collection an app writes by itself, so it holds its values without an envelope.
#pragma warning disable STRICT1020
public sealed class PictureNumbers(IReadOnlyList<int> numbers, int total) : IEnumerable<int>
#pragma warning restore STRICT1020
{
    public IEnumerator<int> GetEnumerator() => numbers.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public override string ToString() => $"{numbers.Count} of {total}";
}
