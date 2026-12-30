namespace Apia.Tests.Foreign;

/// <summary>Title with a year.</summary>
// Two titles are equal if their years match and their texts differ at most in upper and lower case. This breaks the rules
// on purpose, because it stands for a result from an app without Snippers. Don't use it as a model for our code.
#pragma warning disable SNIP1003_InterfaceRequired, SNIP1009_RecordBehaviour, SNIP1028_Inheritance
public sealed record DatedTitle(string Title, int Year) : CaselessTitle(Title)
#pragma warning restore SNIP1003_InterfaceRequired, SNIP1009_RecordBehaviour, SNIP1028_Inheritance
{
    public bool Equals(DatedTitle? other) => base.Equals(other) && other is { } given && given.Year == Year;

    public override int GetHashCode() => base.GetHashCode();
}
