namespace Apia.File;

/// <summary>Every entity of an index, streamed from one state, with its generation.</summary>
public sealed record IndexedBodies(long Generation, IAsyncEnumerable<StoredEntity> Entities);
