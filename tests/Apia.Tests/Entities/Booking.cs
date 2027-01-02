namespace Apia.Tests.Entities;

/// <summary>Booking where everything except the id may be missing.</summary>
public sealed record Booking(Guid BookingId)
{
    public int? Seats { get; init; }
    public long? Distance { get; init; }
    public decimal? Price { get; init; }
    public bool? IsPaid { get; init; }
    public Guid? GuestId { get; init; }
    public Guid? CancelledBy { get; init; }
    public DateOnly? Until { get; init; }
    public string? Remark { get; init; }
}
