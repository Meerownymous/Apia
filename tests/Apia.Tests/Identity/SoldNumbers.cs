namespace Apia.Tests.Identity;

/// <summary>The numbers of the sold pictures.</summary>
// It stands for a list an app derives from the one of the SDK.
public sealed class SoldNumbers(IEnumerable<int> numbers) : List<int>(numbers);
