namespace Apia.Tests.Entities;

/// <summary>Recording of a concert, with start, length in seconds and performers.</summary>
public sealed record Recording(Guid RecordingId, Guid ConcertId, DateTime RecordedAt, decimal Seconds, string[] Performers);
