namespace Apia.Tests.Entities;

/// <summary>An album with a title and tracks, released on a day of the week.</summary>
public sealed record Album(Guid AlbumId, string Title, Track[] Tracks, DayOfWeek Released);
