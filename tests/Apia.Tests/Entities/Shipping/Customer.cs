namespace Apia.Tests.Entities.Shipping;

/// <summary>A customer who is delivered to, sharing its name with the one who buys.</summary>
public sealed record Customer(Guid CustomerId, string Address);
