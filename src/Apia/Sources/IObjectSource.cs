using OneOf;

namespace Apia.Sources;

/// <summary>Source of objects, one of each class.</summary>
public interface IObjectSource
{
    /// <summary>Object of the class, made from the state if there is none.</summary>
    TObject Object<TObject, TState>(TState state, Func<TState, TObject> stateAsObject)
        where TObject : notnull;

    /// <summary>Object of the class, or <see cref="None"/>.</summary>
    OneOf<TObject, None> Object<TObject>()
        where TObject : notnull;
}
