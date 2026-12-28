using OneOf;

namespace Apia.Tests.Foreign;

/// <summary>Number or title of a picture.</summary>
// Its text also says how many pictures were searched.
// Breaks the rules on purpose: stands for a result of an app without Strictify. No model for our code.
#pragma warning disable STRICT1003
public sealed class NumberOrTitle(OneOf<int, string> found, int searched) : OneOfBase<int, string>(found)
#pragma warning restore STRICT1003
{
    public override string ToString() => $"{Value}, of {searched}";
}
