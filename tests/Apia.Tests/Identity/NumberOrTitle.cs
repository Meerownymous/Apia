using OneOf;

namespace Apia.Tests.Identity;

/// <summary>Number or title of a picture.</summary>
// Its text also says how many pictures were searched.
// Stands for a union class an app writes itself.
#pragma warning disable STRICT1003
public sealed class NumberOrTitle(OneOf<int, string> found, int searched) : OneOfBase<int, string>(found)
#pragma warning restore STRICT1003
{
    public override string ToString() => $"{Value}, of {searched}";
}
