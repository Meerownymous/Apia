using Apia.Tests.Foreign;

namespace Apia.Tests.Identity;

/// <summary>Title with a number, which inherits from a title with its own Equals.</summary>
// A query of an app may answer a record that inherits.
#pragma warning disable SNIP1028_Inheritance
public sealed record NumberedTitle(string Title, int Number) : CaselessTitle(Title);
#pragma warning restore SNIP1028_Inheritance
