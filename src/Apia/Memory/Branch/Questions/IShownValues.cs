namespace Apia.Memory.Branch.Questions;

/// <summary>Values that a result shows to its reader.</summary>
public interface IShownValues
{
    /// <summary>Shown values of the result, as bytes.</summary>
    // The function gives equal values of a class the same id. A result that may hide a value gives different bytes on each
    // call, so it never equals another result.
    byte[] Bytes<T>(T result, Func<Type, object, Guid> sharedId);
}
