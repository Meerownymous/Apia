using Eluvion.Craft;
using Replycate;

namespace Timelines.Eluvion.UseCases;

/// <summary>Done, whatever the value is.</summary>
public sealed class Succeeded<T>() : CraftEnvelope<T, Done>(_ => new Done());
