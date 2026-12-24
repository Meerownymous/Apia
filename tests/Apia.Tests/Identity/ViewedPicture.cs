namespace Apia.Tests.Identity;

/// <summary>A picture that keeps its views private and prints them.</summary>
// It stands for a result that hides a value, as an app without Strictify may write one.
#pragma warning disable STRICT1003, STRICT1009
public sealed record ViewedPicture(int Number) : Picture(Number)
#pragma warning restore STRICT1003, STRICT1009
{
    private readonly int views;

    /// <summary>A picture viewed as often as given.</summary>
    public ViewedPicture(int number, int views) : this(number)
    {
        this.views = views;
    }

    public override string ToString() => $"{Number}, viewed {views} times";
}
