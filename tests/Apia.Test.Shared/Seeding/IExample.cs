namespace Apia.Test.Shared.Seeding;

/// <summary>An entity to test with.</summary>
public interface IExample<T>
{
    /// <summary>The entity, made anew each time it is asked for.</summary>
    T Entity();
}
