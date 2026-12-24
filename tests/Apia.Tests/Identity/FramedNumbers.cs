namespace Apia.Tests.Identity;

/// <summary>The numbers of the framed pictures.</summary>
// It stands for a list an app derives from the one of the SDK.
public sealed class FramedNumbers(IEnumerable<int> numbers) : List<int>(numbers);
