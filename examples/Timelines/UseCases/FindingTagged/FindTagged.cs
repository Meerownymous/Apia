namespace Timelines.UseCases.FindingTagged;

/// <summary>A person's wish to find all their posts carrying a label, wherever they put them.</summary>
public sealed record FindTagged(Guid OwnerId, string Label);
