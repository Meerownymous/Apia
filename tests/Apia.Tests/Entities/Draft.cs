namespace Apia.Tests.Entities;

/// <summary>A draft of an entity, with an id of its own.</summary>
public sealed record Draft<T>(Guid DraftId, T Entity);
