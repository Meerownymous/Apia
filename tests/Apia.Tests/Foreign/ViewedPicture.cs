using Apia.Tests.Identity;

namespace Apia.Tests.Foreign;

/// <summary>Picture with a private view count that only shows up in its text.</summary>
// This breaks the rules on purpose, because it stands for a result from an app without Snippers. Don't use it as a model
// for our code.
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
