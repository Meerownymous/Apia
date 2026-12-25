namespace SocialNetwork.Membership.UseCases.Members;

/// <summary>Outcome: the network has no such member.</summary>
public readonly record struct NoSuchMember(Guid MemberId);
