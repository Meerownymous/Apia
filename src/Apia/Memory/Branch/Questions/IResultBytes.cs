namespace Apia.Memory.Branch.Questions;

/// <summary>Results as bytes.</summary>
public interface IResultBytes
{
    /// <summary>Result as bytes.</summary>
    // The function gives equal values of a class the same id.
    byte[] Bytes<T>(T result, Func<Type, object, Guid> sharedId);
}
