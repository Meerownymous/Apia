using Apia.Tests.Foreign;

namespace Apia.Tests.Identity;

/// <summary>Title with a number, which inherits from a title with its own Equals.</summary>
// A query of an app may answer a record that inherits.
#pragma warning disable STRICT1028
public sealed record NumberedTitle(string Title, int Number) : CaselessTitle(Title);
#pragma warning restore STRICT1028
