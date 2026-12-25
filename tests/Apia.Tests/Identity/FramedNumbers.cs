namespace Apia.Tests.Identity;

/// <summary>Numbers of the framed pictures.</summary>
// Stands for a class of an app that inherits from List.
public sealed class FramedNumbers(IEnumerable<int> numbers) : List<int>(numbers);
