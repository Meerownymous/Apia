namespace Apia.Tests.Identity;

/// <summary>Picture with a private count of its views, which only its text shows.</summary>
// Stands for a result with a hidden value, as an app without Strictify may write one.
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
