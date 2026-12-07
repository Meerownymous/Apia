using Apia.Memory.Branch.Commit;
using OneOf;

namespace Timelines.UseCases;

/// <summary>Envelope for a use case that writes and has three outcomes, the first being success and the last <see cref="Stale"/>.</summary>
public abstract class WritingUseCaseEnvelope<TRequest, T0, T1> : UseCaseEnvelope<TRequest, OneOf<T0, T1, Stale>>
{
    /// <summary>The use case whose body ends in the answer it is handed.</summary>
    public WritingUseCaseEnvelope(Func<TRequest, IAnswer<T0, OneOf<T0, T1, Stale>>, Task<OneOf<T0, T1, Stale>>> inner)
        : base(request =>
            inner(
                request,
                new OpenAnswer<T0, OneOf<T0, T1, Stale>>(success => success, stale => stale)
            )
        ) { }
}

/// <summary>Envelope for a use case that writes and has four outcomes, the first being success and the last <see cref="Stale"/>.</summary>
public abstract class WritingUseCaseEnvelope<TRequest, T0, T1, T2> : UseCaseEnvelope<TRequest, OneOf<T0, T1, T2, Stale>>
{
    /// <summary>The use case whose body ends in the answer it is handed.</summary>
    public WritingUseCaseEnvelope(Func<TRequest, IAnswer<T0, OneOf<T0, T1, T2, Stale>>, Task<OneOf<T0, T1, T2, Stale>>> inner)
        : base(request =>
            inner(
                request,
                new OpenAnswer<T0, OneOf<T0, T1, T2, Stale>>(success => success, stale => stale)
            )
        ) { }
}
