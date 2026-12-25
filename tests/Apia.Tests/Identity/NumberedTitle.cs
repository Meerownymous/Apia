namespace Apia.Tests.Identity;

/// <summary>A title with a number, which inherits from a title with an Equals of its own.</summary>
public sealed record NumberedTitle(string Title, int Number) : CaselessTitle(Title);
