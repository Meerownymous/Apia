using OneOf;

namespace Apia.Kinds;

/// <summary>One value for each kind, the first of them given from the start.</summary>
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
