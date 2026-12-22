namespace Apia.Tests.Entities;

/// <summary>A rental that ends on a day.</summary>
public sealed record Rental(Guid RentalId, DateOnly DueOn);
