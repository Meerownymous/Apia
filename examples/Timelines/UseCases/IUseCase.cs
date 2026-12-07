using Timelines.UseCases.Timelines.TimelineListing;
using Timelines.UseCases.Timelines.TimelinePosting;

namespace Timelines.UseCases;

/// <summary>A piece of work a person asks of the application, answered with one outcome.</summary>
public interface IUseCase<in TRequest, TOutcome>
{
    /// <summary>Does what the request asks and answers what came of it.</summary>
    Task<TOutcome> Run(TRequest request);
}
