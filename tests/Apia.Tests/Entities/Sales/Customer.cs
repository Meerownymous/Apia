namespace Apia.Tests.Entities.Sales;

/// <summary>Customer who buys something.</summary>
// Another entity, in Shipping, has the same name.
public sealed record Customer(Guid CustomerId, string Name);
