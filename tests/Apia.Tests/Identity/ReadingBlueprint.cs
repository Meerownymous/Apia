using Apia.Indexes;
using Apia.Memory.Blueprint;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>Blueprint of readings, with an index by sensor and moment.</summary>
public sealed class ReadingBlueprint()
    : BlueprintEnvelope(
        new EntityBlueprint<Reading>(
            reading => reading.ReadingId,
            new EntityIndexes<Reading>(reading => new { reading.SensorId, reading.MeasuredAt })
        )
    );
