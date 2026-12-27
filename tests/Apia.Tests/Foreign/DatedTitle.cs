namespace Apia.Tests.Foreign;

/// <summary>Title with a year.</summary>
// Two are equal if the years are the same and only capital and small letters differ.
// Breaks the rules on purpose: stands for a result of an app without Strictify. No model for our code.
#pragma warning disable STRICT1003, STRICT1009, STRICT1028
public sealed record DatedTitle(string Title, int Year) : CaselessTitle(Title)
#pragma warning restore STRICT1003, STRICT1009, STRICT1028
{
    public bool Equals(DatedTitle? other) => base.Equals(other) && other is { } given && given.Year == Year;

    public override int GetHashCode() => base.GetHashCode();
}
