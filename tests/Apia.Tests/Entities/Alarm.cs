namespace Apia.Tests.Entities;

/// <summary>Alarm of a level that was raised at a moment.</summary>
public sealed record Alarm(Guid AlarmId, AlarmLevel Level, DateTimeOffset RaisedAt);
