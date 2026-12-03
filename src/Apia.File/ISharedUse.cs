namespace Apia.File;

/// <summary>
/// Use of something that any number of callers have at once, for the span of a piece of work. The work
/// runs beside every other caller's and waits for none of them; it waits only while something has sole
/// use of the same thing. That is what lets work whose one constraint is to stay clear of an
/// indivisible step wait for that step and run freely beside everything else.
/// </summary>
public interface ISharedUse
{
    /// <summary>
    /// The outcome of the given work, run while nothing has sole use of what this guards. It is given
    /// back however the work ends, so work that throws leaves the next caller able to take it.
    /// </summary>
    Task<TOutcome> Outcome<TOutcome>(Func<Task<TOutcome>> work);
}
