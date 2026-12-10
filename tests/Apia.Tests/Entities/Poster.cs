namespace Apia.Tests.Entities;

/// <summary>The poster of a concert: its title.</summary>
public sealed record Poster(Guid PosterId, string Title);
