namespace Apia.Tests.Foreign;

/// <summary>Title that equals another one if only capital and small letters differ.</summary>
// Breaks the rules on purpose: stands for a result of an app without Snippers. No model for our code.
#pragma warning disable SNIP1003_InterfaceRequired, SNIP1009_RecordBehaviour
public record CaselessTitle(string Title)
#pragma warning restore SNIP1003_InterfaceRequired, SNIP1009_RecordBehaviour
{
    public virtual bool Equals(CaselessTitle? other) =>
        other is { } given && given.Title.Equals(Title, StringComparison.OrdinalIgnoreCase);

    public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Title);
}
