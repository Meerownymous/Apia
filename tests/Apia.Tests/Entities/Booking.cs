namespace Apia.Tests.Entities;

/// <summary>Booking in which everything but the id may be missing.</summary>
// An app may store an entity with a ?, and this one holds Apia to it.
#pragma warning disable STRICT1026
public sealed record Booking(Guid BookingId)
{
    public int? Seats { get; init; }
    public long? Distance { get; init; }
    public decimal? Price { get; init; }
    public bool? IsPaid { get; init; }
    public Guid? GuestId { get; init; }
    public DateOnly? Until { get; init; }
    public string? Remark { get; init; }
}
#pragma warning restore STRICT1026
