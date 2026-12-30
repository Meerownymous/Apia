namespace Apia.Test.Shared.Seeding;

/// <summary>Example of an entity.</summary>
public interface IExample<T>
{
    /// <summary>New example object each time.</summary>
    T Entity();
}
