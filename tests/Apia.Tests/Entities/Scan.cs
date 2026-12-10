namespace Apia.Tests.Entities;

/// <summary>A scanned invoice: its owner.</summary>
public sealed record Scan(Guid ScanId, Guid OwnerId);
