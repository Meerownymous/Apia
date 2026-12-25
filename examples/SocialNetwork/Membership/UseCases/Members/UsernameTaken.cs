namespace SocialNetwork.Membership.UseCases.Members;

/// <summary>The outcome that another member already has the username.</summary>
public readonly record struct UsernameTaken(string Username);
