using Eluvion.Craft;
using OneOf.Types;

namespace SocialNetwork.Eluvion.UseCases;

/// <summary>Success, whatever the value is.</summary>
public sealed class Succeeded<T>() : CraftEnvelope<T, Success>(_ => new Success());
