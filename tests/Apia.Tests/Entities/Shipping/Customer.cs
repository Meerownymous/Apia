namespace Apia.Tests.Entities.Shipping;

/// <summary>Customer who gets a delivery.</summary>
// Another entity, in Sales, has the same name.
public sealed record Customer(Guid CustomerId, string Address);
