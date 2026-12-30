using OneOf;

namespace Apia.Tests.Foreign;

/// <summary>Number or title of a picture.</summary>
// Its text also says how many pictures were searched. This breaks the rules on purpose, because it stands for a result from
// an app without Snippers. Don't use it as a model for our code.
#pragma warning disable SNIP1003_InterfaceRequired
public sealed class NumberOrTitle(OneOf<int, string> found, int searched) : OneOfBase<int, string>(found)
#pragma warning restore SNIP1003_InterfaceRequired
{
    public override string ToString() => $"{Value}, of {searched}";
}
