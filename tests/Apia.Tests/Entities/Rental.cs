namespace Apia.Tests.Entities;

/// <summary>Rental that is due back on a certain day.</summary>
public sealed record Rental(Guid RentalId, DateOnly DueOn);
