using System.Text.Json.Serialization;
using Apia.Tests.Identity;

namespace Apia.Tests.Entities;

/// <summary>Shift of a worker, whose beginning is stored in whole seconds.</summary>
public sealed record Shift(
    Guid ShiftId,
    Guid WorkerId,
    [property: JsonConverter(typeof(WholeSecondsConverter))] DateTimeOffset BeganAt
);
