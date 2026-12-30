using System.Net.Mail;

namespace Apia.Tests.Foreign;

/// <summary>Email address with a label.</summary>
// This breaks the rules on purpose, because it stands for a result from an app without Snippers. Don't use it as a model
// for our code.
#pragma warning disable SNIP1003_InterfaceRequired, SNIP1010_PublicMember
public sealed class LabelledAddress(string address, string label) : MailAddress(address), IEquatable<LabelledAddress>
{
    public string Label { get; } = label;

    public bool Equals(LabelledAddress? other) =>
        other is { } given && given.Address == Address && given.Label == Label;
}
#pragma warning restore SNIP1003_InterfaceRequired, SNIP1010_PublicMember
