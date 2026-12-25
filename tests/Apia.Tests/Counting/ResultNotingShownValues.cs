using Apia.Memory.Branch.Questions;

namespace Apia.Tests.Counting;

/// <summary>Shown values that note every result they are asked about.</summary>
public sealed class ResultNotingShownValues(IShownValues inner, List<object?> askedResults) : IShownValues
{
    public byte[] Bytes<T>(T result, Func<Type, object, Guid> sharedId)
    {
        askedResults.Add(result);
        return inner.Bytes(result, sharedId);
    }
}
