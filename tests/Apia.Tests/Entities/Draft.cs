namespace Apia.Tests.Entities;

/// <summary>Draft of an entity, with its own id.</summary>
public sealed record Draft<T>(Guid DraftId, T Entity);
