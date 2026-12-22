namespace Apia.Tests.Entities;

/// <summary>A draft of an entity, under an id of its own.</summary>
public sealed record Draft<T>(Guid DraftId, T Content);
