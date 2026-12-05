namespace Timelines.Tests.Given;

/// <summary>Something a test starts from, brought about through the use cases.</summary>
public interface IGiven<T>
{
    /// <summary>What came about.</summary>
    Task<T> Result();
}
