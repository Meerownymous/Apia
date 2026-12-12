namespace SocialNetwork.Membership.UseCases.Members;

/// <summary>The outcome that another member holds the username.</summary>
public readonly record struct UsernameTaken(string Username);
