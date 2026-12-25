namespace Apia.Tests.Identity;

/// <summary>A title that equals another one if they differ only in capital and small letters.</summary>
// It stands for a result of an app that has an Equals of its own.
#pragma warning disable STRICT1003, STRICT1009
public record CaselessTitle(string Title)
#pragma warning restore STRICT1003, STRICT1009
{
    public virtual bool Equals(CaselessTitle? other) =>
        other is { } given && given.Title.Equals(Title, StringComparison.OrdinalIgnoreCase);

    public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Title);
}
