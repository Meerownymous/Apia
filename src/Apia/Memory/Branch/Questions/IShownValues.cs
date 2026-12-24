namespace Apia.Memory.Branch.Questions;

/// <summary>The values that results show to whoever reads them.</summary>
public interface IShownValues
{
    /// <summary>The values the result shows, as bytes; the function gives equal values of a class the id they share.</summary>
    // A result that may hide a value gives other bytes at each call, so nothing it is compared to looks equal.
    byte[] Bytes<T>(T result, Func<Type, object, Guid> sharedId);
}
