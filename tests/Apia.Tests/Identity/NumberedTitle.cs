namespace Apia.Tests.Identity;

/// <summary>A title with a number, beside an equality it inherits.</summary>
public sealed record NumberedTitle(string Title, int Number) : CaselessTitle(Title);
