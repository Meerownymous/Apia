namespace Apia.Test.Shared.Seeding;

/// <summary>An example of an entity.</summary>
public interface IExample<T>
{
    /// <summary>The entity, made anew each time it is asked for.</summary>
    T Entity();
}
