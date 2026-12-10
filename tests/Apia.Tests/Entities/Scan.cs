namespace Apia.Tests.Entities;

/// <summary>What a use case keeps about a scanned invoice, the details of a blob type its owner alone sees.</summary>
public sealed record Scan(Guid ScanId, Guid OwnerId);
