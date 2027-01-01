namespace Apia.Tests.Entities;

/// <summary>Seat with its guests, and no guests while it is free.</summary>
public sealed record Seat(Guid SeatId, string Label, Guid[] Guests);
