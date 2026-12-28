namespace Apia.Tests.Foreign;

/// <summary>Title with a year.</summary>
// Two are equal if the years are the same and only capital and small letters differ.
// Breaks the rules on purpose: stands for a result of an app without Snippers. No model for our code.
#pragma warning disable SNIP1003_InterfaceRequired, SNIP1009_RecordBehaviour, SNIP1028_Inheritance
public sealed record DatedTitle(string Title, int Year) : CaselessTitle(Title)
#pragma warning restore SNIP1003_InterfaceRequired, SNIP1009_RecordBehaviour, SNIP1028_Inheritance
{
    public bool Equals(DatedTitle? other) => base.Equals(other) && other is { } given && given.Year == Year;

    public override int GetHashCode() => base.GetHashCode();
}
