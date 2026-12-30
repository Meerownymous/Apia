namespace Apia.Tests.Identity;

/// <summary>Numbers of the framed pictures.</summary>
// This stands for a class in an app that inherits from List.
public sealed class FramedNumbers(IEnumerable<int> numbers) : List<int>(numbers);
