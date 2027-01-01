namespace Apia.Tests.Entities;

/// <summary>Value that a sensor measured at a moment.</summary>
public sealed record Reading(Guid ReadingId, Guid SensorId, DateTimeOffset MeasuredAt);
