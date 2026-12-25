namespace Apia.Tests.Entities.Shipping;

/// <summary>A customer who gets a delivery.</summary>
// Another entity, in Sales, has the same name.
public sealed record Customer(Guid CustomerId, string Address);
