namespace Apia.Test.Shared.Seeding;

/// <summary>An example of an entity.</summary>
public interface IExample<T>
{
    /// <summary>A new object of the example each time.</summary>
    T Entity();
}
