using OneOf;

namespace Apia.Sources;

/// <summary>Source that has one object from the start.</summary>
public sealed class PresetObjectSource<TPreset>(TPreset preset) : IObjectSource
    where TPreset : notnull
{
    private readonly StickyObjectSource objects = new((typeof(TPreset).TypeHandle.Value, preset));

    public TObject Object<TObject, TState>(TState state, Func<TState, TObject> stateAsObject)
        where TObject : notnull =>
        objects.Object(state, stateAsObject);

    public OneOf<TObject, None> Object<TObject>()
        where TObject : notnull =>
        objects.Object<TObject>();
}
