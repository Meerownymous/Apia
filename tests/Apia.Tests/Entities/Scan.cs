namespace Apia.Tests.Entities;

/// <summary>The details of a scanned invoice, which is a blob.</summary>
public sealed record Scan(Guid ScanId, Guid OwnerId);
