using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Readings of the sensors after a start, and the newest one until then.</summary>
public sealed class NewestReadingsQuery(DateTimeOffset start, params Guid[] sensorIds)
    : AggregateQueryEnvelope<Reading>(
        new NewestByKeyQuery<Reading, Guid>(reading => reading.SensorId, sensorIds, reading => reading.MeasuredAt, start)
    )
{
    /// <summary>Only the newest reading of each sensor.</summary>
    public NewestReadingsQuery(params Guid[] sensorIds) : this(DateTimeOffset.MaxValue, sensorIds)
    {
    }
}
