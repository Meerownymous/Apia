using Apia.Test.Shared;

namespace Apia.Tests.Identity;

/// <summary>The numbers of some pictures of an album, which prints how many it holds in all.</summary>
public sealed class PictureNumbers(IReadOnlyList<int> numbers, int total) : EnumerableEnvelope<int>(numbers)
{
    public override string ToString() => $"{this.Count()} of {total}";
}
