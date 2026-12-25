namespace Apia.Tests.Entities;

/// <summary>Rental to be returned on a day.</summary>
public sealed record Rental(Guid RentalId, DateOnly DueOn);
