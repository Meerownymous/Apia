namespace Apia.Tests.Entities.Sales;

/// <summary>A customer who buys, sharing its name with the one who is delivered to.</summary>
public sealed record Customer(Guid CustomerId, string Name);
