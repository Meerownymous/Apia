using OneOf;

namespace Apia.Tests.Identity;

/// <summary>The number of a picture or its title, which prints how many pictures were searched.</summary>
// It stands for a union an app derives by itself.
#pragma warning disable STRICT1003
public sealed class NumberOrTitle(OneOf<int, string> found, int searched) : OneOfBase<int, string>(found)
#pragma warning restore STRICT1003
{
    public override string ToString() => $"{Value}, of {searched}";
}
