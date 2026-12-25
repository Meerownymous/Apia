namespace Apia.Tests.Entities;

/// <summary>A recording of a concert, with its start, its length in seconds and the people who play.</summary>
public sealed record Recording(Guid RecordingId, Guid ConcertId, DateTime RecordedAt, decimal Seconds, string[] Performers);
