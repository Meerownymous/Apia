using Eluvion.Craft;
using OneOf.Types;

namespace Timelines.Eluvion.UseCases;

/// <summary>Success, whatever the value is.</summary>
public sealed class Succeeded<T>() : CraftEnvelope<T, Success>(_ => new Success());
