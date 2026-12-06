using Timelines.Clock;

namespace Timelines.Tests.Given;

/// <summary>A clock that moves one minute on with every look, so that posts differ in time.</summary>
public sealed class StepClock : IClock
{
    private DateTime now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    public DateTime Moment()
    {
        now = now.AddMinutes(1);
        return now;
    }
}
