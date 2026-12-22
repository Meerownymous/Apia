namespace Apia.Tests.Entities;

/// <summary>A booking that may leave everything open but its id.</summary>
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
