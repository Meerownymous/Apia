namespace Apia.Tests.Identity;

/// <summary>A title of a year, which equals another one of that year whatever the case of their letters.</summary>
// It stands for a result with an equality of its own that adds to the one it inherits.
#pragma warning disable STRICT1003, STRICT1009
public sealed record DatedTitle(string Title, int Year) : CaselessTitle(Title)
#pragma warning restore STRICT1003, STRICT1009
{
    public bool Equals(DatedTitle? other) => base.Equals(other) && other is { } given && given.Year == Year;

    public override int GetHashCode() => base.GetHashCode();
}
