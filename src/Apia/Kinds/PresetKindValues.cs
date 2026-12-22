using OneOf;

namespace Apia.Kinds;

/// <summary>Values of many kinds, one given ahead and every other made on its first ask.</summary>
public sealed class PresetKindValues<TPreset>(TPreset preset) : IKindValues
    where TPreset : notnull
{
    private readonly KeptKindValues values = new();

    public TValue Value<TValue, TState>(TState state, Func<TState, TValue> stateAsValue)
        where TValue : notnull =>
        PresetValues()
            .Value(state, stateAsValue);

    public OneOf<TValue, None> KeptValue<TValue>()
        where TValue : notnull =>
        PresetValues()
            .KeptValue<TValue>();

    /// <summary>The values, holding the preset as the value of its kind.</summary>
    private KeptKindValues PresetValues()
    {
        // The first value of a kind stays, so every ask but the first finds the preset there.
        values.Value(preset, static own => own);
        return values;
    }
}
