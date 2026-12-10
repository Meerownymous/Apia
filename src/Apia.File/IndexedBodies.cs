namespace Apia.File;

/// <summary>Every entity an index names, streamed from one state, and the generation of that state.</summary>
public sealed record IndexedBodies(long Generation, IAsyncEnumerable<StoredEntity> Entities);
