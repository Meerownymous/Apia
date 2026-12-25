namespace Apia.Tests.Entities;

/// <summary>A concert, with the id of the blob that is its poster.</summary>
public sealed record Concert(Guid ConcertId, string Name, Guid PosterId);
