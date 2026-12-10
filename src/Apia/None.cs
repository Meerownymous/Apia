namespace Apia;

/// <summary>The answer of a lookup that found nothing, naming the type it was about.</summary>
public readonly record struct None(Type Sought);
