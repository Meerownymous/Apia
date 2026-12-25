using System.Net.Mail;

namespace Apia.Tests.Identity;

/// <summary>A mail address with a label.</summary>
// It stands for a result that inherits from a class of the SDK. It has a typed Equals of its own, but does not override
// Equals(object).
#pragma warning disable STRICT1003, STRICT1010
public sealed class LabelledAddress(string address, string label) : MailAddress(address), IEquatable<LabelledAddress>
{
    public string Label { get; } = label;

    public bool Equals(LabelledAddress? other) =>
        other is { } given && given.Address == Address && given.Label == Label;
}
#pragma warning restore STRICT1003, STRICT1010
