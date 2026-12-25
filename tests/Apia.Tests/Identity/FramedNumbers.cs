namespace Apia.Tests.Identity;

/// <summary>The numbers of the framed pictures.</summary>
// It stands for a list class of an app that inherits from List.
public sealed class FramedNumbers(IEnumerable<int> numbers) : List<int>(numbers);
