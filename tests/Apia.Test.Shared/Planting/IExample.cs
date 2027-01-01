namespace Apia.Test.Shared.Planting;

/// <summary>Example of an entity.</summary>
public interface IExample<T>
{
    /// <summary>New example object each time.</summary>
    T Entity();
}
