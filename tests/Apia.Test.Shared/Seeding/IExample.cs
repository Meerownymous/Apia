namespace Apia.Test.Shared.Seeding;

/// <summary>Example of an entity.</summary>
public interface IExample<T>
{
    /// <summary>New object of the example each time.</summary>
    T Entity();
}
