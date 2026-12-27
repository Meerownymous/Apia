using Apia.Tests.Foreign;

namespace Apia.Tests.Identity;

/// <summary>Title with a number, which inherits from a title with its own Equals.</summary>
public sealed record NumberedTitle(string Title, int Number) : CaselessTitle(Title);
