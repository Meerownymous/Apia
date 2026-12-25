namespace Apia.Tests.Entities.Sales;

/// <summary>A customer who buys something.</summary>
// Another entity, in Shipping, has the same name.
public sealed record Customer(Guid CustomerId, string Name);
