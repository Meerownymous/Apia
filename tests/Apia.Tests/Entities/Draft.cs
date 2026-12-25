namespace Apia.Tests.Entities;

/// <summary>Draft of an entity, with an id of its own.</summary>
public sealed record Draft<T>(Guid DraftId, T Entity);
