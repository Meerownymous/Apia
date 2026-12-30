using Apia.Tests.Foreign;

namespace Apia.Tests.Identity;

/// <summary>Title with a number that inherits from a title with its own Equals.</summary>
// A query in an app may return a record that inherits from another one.
#pragma warning disable SNIP1028_Inheritance
public sealed record NumberedTitle(string Title, int Number) : CaselessTitle(Title);
#pragma warning restore SNIP1028_Inheritance
