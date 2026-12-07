using OneOf;

namespace Apia;

/// <summary>
/// Matches an outcome while it is still on its way, so that one await asks for it and answers it:
/// <c>await branch.Commit().Match(...)</c>.
/// </summary>
public static class OutcomeSmarts
{
    /// <summary>The answer of the case the outcome arrives as.</summary>
    public static async Task<TResult> Match<T0, T1, TResult>(
        this Task<OneOf<T0, T1>> outcome, Func<T0, TResult> first, Func<T1, TResult> second
    )
        => (await outcome).Match(first, second);

    /// <summary>The answer of the case the outcome arrives as.</summary>
    public static async Task<TResult> Match<T0, T1, T2, TResult>(
        this Task<OneOf<T0, T1, T2>> outcome, Func<T0, TResult> first, Func<T1, TResult> second, Func<T2, TResult> third
    )
        => (await outcome).Match(first, second, third);

    /// <summary>The answer of the case the outcome arrives as.</summary>
    public static async Task<TResult> Match<T0, T1, T2, T3, TResult>(
        this Task<OneOf<T0, T1, T2, T3>> outcome,
        Func<T0, TResult> first,
        Func<T1, TResult> second,
        Func<T2, TResult> third,
        Func<T3, TResult> fourth
    )
        => (await outcome).Match(first, second, third, fourth);

    /// <summary>Acts on the case the outcome arrives as.</summary>
    public static async Task Switch<T0, T1>(this Task<OneOf<T0, T1>> outcome, Action<T0> first, Action<T1> second)
        => (await outcome).Switch(first, second);
}
