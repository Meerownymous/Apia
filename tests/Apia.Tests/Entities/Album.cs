namespace Apia.Tests.Entities;

/// <summary>An album of a title with its tracks, released on a day of the week.</summary>
public sealed record Album(Guid AlbumId, string Title, Track[] Tracks, DayOfWeek Released);
