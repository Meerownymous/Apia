namespace Apia.Tests.Identity;

/// <summary>Title that equals another one if only capital and small letters differ.</summary>
// Stands for a result of an app with its own Equals.
#pragma warning disable STRICT1003, STRICT1009
public record CaselessTitle(string Title)
#pragma warning restore STRICT1003, STRICT1009
{
    public virtual bool Equals(CaselessTitle? other) =>
        other is { } given && given.Title.Equals(Title, StringComparison.OrdinalIgnoreCase);

    public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Title);
}
