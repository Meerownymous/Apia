using System.Net.Mail;

namespace Apia.Tests.Identity;

/// <summary>Mail address with a label.</summary>
// Stands for a result that inherits from an SDK class and has a typed Equals, but does not override Equals(object).
#pragma warning disable STRICT1003, STRICT1010
public sealed class LabelledAddress(string address, string label) : MailAddress(address), IEquatable<LabelledAddress>
{
    public string Label { get; } = label;

    public bool Equals(LabelledAddress? other) =>
        other is { } given && given.Address == Address && given.Label == Label;
}
#pragma warning restore STRICT1003, STRICT1010
