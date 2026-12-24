using System.Net.Mail;

namespace Apia.Tests.Identity;

/// <summary>A mail address with a label.</summary>
// It stands for a result that adds to the equality of a class of the SDK, yet leaves that of objects as it was.
#pragma warning disable STRICT1003, STRICT1010
public sealed class LabelledAddress(string address, string label) : MailAddress(address), IEquatable<LabelledAddress>
{
    public string Label { get; } = label;

    public bool Equals(LabelledAddress? other) =>
        other is { } given && given.Address == Address && given.Label == Label;
}
#pragma warning restore STRICT1003, STRICT1010
