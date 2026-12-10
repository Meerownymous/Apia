namespace Apia;

/// <summary>The answer of a lookup that found nothing, naming what it was about.</summary>
public readonly record struct None(Type Sought);
