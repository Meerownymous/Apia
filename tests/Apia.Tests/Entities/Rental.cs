namespace Apia.Tests.Entities;

/// <summary>A rental that has to be returned on a day.</summary>
public sealed record Rental(Guid RentalId, DateOnly DueOn);
