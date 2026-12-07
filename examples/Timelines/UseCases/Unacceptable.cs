using Timelines.UseCases.Timelines.TimelineListing;
using Timelines.UseCases.Timelines.TimelinePosting;

namespace Timelines.UseCases;

/// <summary>The outcome of a request the application cannot take as it was given, saying why.</summary>
public sealed record Unacceptable(string Reason);
