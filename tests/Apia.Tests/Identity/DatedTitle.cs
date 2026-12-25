namespace Apia.Tests.Identity;

/// <summary>A title with a year.</summary>
// Two of them are equal if the years are the same and the titles differ only in capital and small letters.
// It stands for a result whose own Equals adds something to the inherited one.
#pragma warning disable STRICT1003, STRICT1009
public sealed record DatedTitle(string Title, int Year) : CaselessTitle(Title)
#pragma warning restore STRICT1003, STRICT1009
{
    public bool Equals(DatedTitle? other) => base.Equals(other) && other is { } given && given.Year == Year;

    public override int GetHashCode() => base.GetHashCode();
}
