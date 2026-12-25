namespace SocialNetwork.Membership.UseCases.Members;

/// <summary>A person in the network, with a username that nobody else has.</summary>
public sealed record Member(Guid MemberId, string Username);
