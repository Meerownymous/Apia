namespace Apia.Tests.Identity;

/// <summary>Numbers of the sold pictures.</summary>
// This stands for a class in an app that inherits from List.
public sealed class SoldNumbers(IEnumerable<int> numbers) : List<int>(numbers);
