using OneOf;

namespace Apia.Kinds;

/// <summary>Values of many kinds, one given ahead and every other made on its first ask.</summary>
public sealed class PresetKindValues<TPreset>(TPreset preset) : IKindValues
    where TPreset : notnull
{
    private readonly KeptKindValues values = new((typeof(TPreset).TypeHandle.Value, preset));

    public TValue Value<TValue, TState>(TState state, Func<TState, TValue> stateAsValue)
        where TValue : notnull =>
        values.Value(state, stateAsValue);

    public OneOf<TValue, None> KeptValue<TValue>()
        where TValue : notnull =>
        values.KeptValue<TValue>();
}
