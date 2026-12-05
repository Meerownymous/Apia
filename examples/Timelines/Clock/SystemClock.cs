namespace Timelines.Clock;

/// <summary>The clock of the machine the application runs on.</summary>
public sealed class SystemClock : IClock
{
    public DateTime Moment() => DateTime.UtcNow;
}
