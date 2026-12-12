namespace SocialNetwork.Membership.UseCases.Members;

/// <summary>The outcome that the network has no such member.</summary>
public readonly record struct NoSuchMember(Guid MemberId);
