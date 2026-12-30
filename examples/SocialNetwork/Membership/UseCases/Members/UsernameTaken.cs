namespace SocialNetwork.Membership.UseCases.Members;

/// <summary>Outcome: another member already has the username.</summary>
public readonly record struct UsernameTaken(string Username);
