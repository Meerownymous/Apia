namespace SocialNetwork.Membership.UseCases.Members;

/// <summary>Person in the network, with a unique username.</summary>
public sealed record Member(Guid MemberId, string Username);
