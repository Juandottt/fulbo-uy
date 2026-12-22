namespace FulboUY.Application.Permissions;

/// <summary>The authenticated user asking for a match, as read from the token.</summary>
public sealed record MatchCaller(Guid UserId, bool IsAdmin);
