namespace Apia.Tests.Identity;

/// <summary>The numbers of the sold pictures.</summary>
// It stands for a list class of an app that inherits from List.
public sealed class SoldNumbers(IEnumerable<int> numbers) : List<int>(numbers);
