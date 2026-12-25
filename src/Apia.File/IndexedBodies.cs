namespace Apia.File;

/// <summary>Every entity of an index, streamed from one state, and the generation of that state.</summary>
public sealed record IndexedBodies(long Generation, IAsyncEnumerable<StoredEntity> Entities);
