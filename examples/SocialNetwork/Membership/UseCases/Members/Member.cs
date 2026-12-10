namespace SocialNetwork.Membership.UseCases.Members;

/// <summary>A person in the network, under a username that nobody else holds.</summary>
public sealed record Member(Guid MemberId, string Username);
