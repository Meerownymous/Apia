namespace Apia.Memory.Branch.Questions;

/// <summary>The values that a result shows to its reader.</summary>
public interface IShownValues
{
    /// <summary>The shown values of the result, as bytes.</summary>
    // The function gives equal values of a class one id.
    // A result that may hide a value gives other bytes at each call, so it equals no other result.
    byte[] Bytes<T>(T result, Func<Type, object, Guid> sharedId);
}
