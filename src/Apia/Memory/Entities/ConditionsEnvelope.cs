namespace Apia.Memory.Entities;

/// <summary>Answers as the given <see cref="IConditions"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class ConditionsEnvelope : IConditions
{
    private readonly IConditions inner;

    /// <summary>Answers as the one given.</summary>
    public ConditionsEnvelope(IConditions inner) => this.inner = inner;

    public ICondition<T> Condition<T>() => inner.Condition<T>();
}
