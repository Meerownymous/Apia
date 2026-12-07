using Timelines.UseCases.Timelines.TimelineListing;
using Timelines.UseCases.Timelines.TimelinePosting;

namespace Timelines.UseCases;

/// <summary>The outcome of a deletion that took place, naming what is gone.</summary>
public readonly record struct Deleted(Guid Id);
