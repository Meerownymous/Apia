using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>
/// The fingerprint of a query's answer, the same for two answers that show the same values, whatever order several
/// results come in; an answer that shows no values gets a fingerprint of its own each time, so it counts as changed.
/// </summary>
public sealed class AnswerFingerprint<T> : ProjectionQueryEnvelope<string>
{
    // Fields count beside properties, so an answer held in a tuple or in fields compares by what it holds.
    private static readonly JsonSerializerOptions Canonical = new()
    {
        IncludeFields = true,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { ShowOutcome, ShowUnequal } }
    };

    /// <summary>The fingerprint of the results the lambda streams.</summary>
    public AnswerFingerprint(Func<IRecall, IAsyncEnumerable<T>> results) : base(recall =>
        Sum(
            results(recall)
        )
    )
    {
    }

    /// <summary>The fingerprint of the one result the lambda answers.</summary>
    public AnswerFingerprint(Func<IRecall, Task<T>> result) : this(recall =>
        Single(
            result(recall)
        )
    )
    {
    }

    private static async IAsyncEnumerable<T> Single(Task<T> result)
    {
        yield return await result;
    }

    /// <summary>
    /// The sum of the hashes of the results, modulo 2^256, which holds every result as often as it came and whatever
    /// order it came in.
    /// </summary>
    private static async Task<string> Sum(IAsyncEnumerable<T> results)
    {
        var sum = new byte[SHA256.HashSizeInBytes];
        await foreach (var result in results)
            Add(
                sum,
                SHA256.HashData(
                    Shown(result!)
                )
            );
        return Convert.ToHexString(sum);
    }

    /// <summary>Adds the addend into the sum, both read as unsigned big-endian numbers, dropping the carry out of the top byte.</summary>
    private static void Add(byte[] sum, byte[] addend)
    {
        var carry = 0;
        for (var index = sum.Length - 1; index >= 0; index--)
        {
            var total = sum[index] + addend[index] + carry;
            sum[index] = (byte)total;
            carry = total >> 8;
        }
    }

    /// <summary>The values the result shows, as the JSON of the type it is.</summary>
    private static byte[] Shown(object result)
    {
        byte[] shown;
        try
        {
            shown = JsonSerializer.SerializeToUtf8Bytes(result, Canonical);
        }
        catch (Exception)
        {
            // A read answers even where its result fits no JSON; such a result compares equal to none.
            shown = Guid.NewGuid()
                .ToByteArray();
        }
        return shown;
    }

    /// <summary>Has a union show the outcome it holds, since it refuses to show the others.</summary>
    private static void ShowOutcome(JsonTypeInfo type)
    {
        if (type.Type.IsAssignableTo(typeof(IOneOf)))
            foreach (var other in Others(type))
                type.Properties.Remove(other);
    }

    /// <summary>What a union shows beside the outcome it holds and the place of that outcome.</summary>
    private static IReadOnlyCollection<JsonPropertyInfo> Others(JsonTypeInfo union) =>
        union.Properties
            .Where(shown => shown.Name is not (nameof(IOneOf.Value) or nameof(IOneOf.Index)))
            .ToList();

    /// <summary>Has an object that shows no value, a blob among them, show a fresh one, so it equals none.</summary>
    private static void ShowUnequal(JsonTypeInfo type)
    {
        if (type.Kind == JsonTypeInfoKind.Object && type.Properties.Count == 0)
        {
            var fresh = type.CreateJsonPropertyInfo(typeof(Guid), "Fresh");
            fresh.Get = _ => Guid.NewGuid();
            type.Properties.Add(fresh);
        }
    }
}
