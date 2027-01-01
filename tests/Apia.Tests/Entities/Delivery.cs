namespace Apia.Tests.Entities;

/// <summary>Parcel handed over in a district at a moment.</summary>
public sealed record Delivery(Guid DeliveryId, string District, DateTimeOffset DeliveredAt);
