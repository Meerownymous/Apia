using Apia.Tests.Identity;

namespace Apia.Tests.Foreign;

/// <summary>Picture with a private count of its views, which only its text shows.</summary>
// Breaks the rules on purpose: stands for a result of an app without Snippers. No model for our code.
#pragma warning disable SNIP1003_InterfaceRequired, SNIP1009_RecordBehaviour
public sealed record ViewedPicture(int Number)
#pragma warning restore SNIP1003_InterfaceRequired, SNIP1009_RecordBehaviour
{
    private readonly int views;

    public ViewedPicture(int number, int views) : this(number)
    {
        this.views = views;
    }

    public override string ToString() => $"{Number}, viewed {views} times";
}
