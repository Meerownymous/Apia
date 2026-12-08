namespace Timelines.Clock;

/// <summary>The time a use case stamps what it posts with.</summary>
public interface IClock
{
    /// <summary>The current moment in UTC.</summary>
    DateTime Moment();
}
