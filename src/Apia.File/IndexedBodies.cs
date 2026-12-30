namespace Apia.File;

/// <summary>Every entity in an index, streamed from one state, with the generation of the index.</summary>
public sealed record IndexedBodies(long Generation, IAsyncEnumerable<StoredEntity> Entities);
