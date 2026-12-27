using Apia.Tests.Identity;

namespace Apia.Tests.Foreign;

/// <summary>Picture with a private count of its views, which only its text shows.</summary>
// Breaks the rules on purpose: stands for a result of an app without Strictify. No model for our code.
#pragma warning disable STRICT1003, STRICT1009
public sealed record ViewedPicture(int Number) : Picture(Number)
#pragma warning restore STRICT1003, STRICT1009
{
    private readonly int views;

    public ViewedPicture(int number, int views) : this(number)
    {
        this.views = views;
    }

    public override string ToString() => $"{Number}, viewed {views} times";
}
