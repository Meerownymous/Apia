namespace Apia.Tests.Entities;

/// <summary>A concert, referring by id to the blob of its poster.</summary>
public sealed record Concert(Guid ConcertId, string Name, Guid PosterId);
