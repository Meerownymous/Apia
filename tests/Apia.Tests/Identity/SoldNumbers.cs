namespace Apia.Tests.Identity;

/// <summary>Numbers of the sold pictures.</summary>
// Stands for a class of an app that inherits from List.
public sealed class SoldNumbers(IEnumerable<int> numbers) : List<int>(numbers);
