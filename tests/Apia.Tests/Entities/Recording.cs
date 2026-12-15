namespace Apia.Tests.Entities;

/// <summary>A recording of a concert: when it began, how many seconds it runs and who plays in it.</summary>
public sealed record Recording(Guid RecordingId, Guid ConcertId, DateTime RecordedAt, decimal Seconds, string[] Performers);
