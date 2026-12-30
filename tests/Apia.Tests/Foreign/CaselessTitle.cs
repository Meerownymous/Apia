namespace Apia.Tests.Foreign;

/// <summary>Title that ignores upper and lower case when it is compared.</summary>
// This breaks the rules on purpose, because it stands for a result from an app without Snippers. Don't use it as a model
// for our code.
#pragma warning disable SNIP1003_InterfaceRequired, SNIP1009_RecordBehaviour
public record CaselessTitle(string Title)
#pragma warning restore SNIP1003_InterfaceRequired, SNIP1009_RecordBehaviour
{
    public virtual bool Equals(CaselessTitle? other) =>
        other is { } given && given.Title.Equals(Title, StringComparison.OrdinalIgnoreCase);

    public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Title);
}
