using Ilmi.Modules.UsersIdentity.Application.Abstractions;

namespace Ilmi.Modules.UsersIdentity.Application.Services;

public sealed record AuthenticatedSession(Guid SessionId, Guid UserId, string UserType);

/// <summary>Resolves an opaque session token to a signed-in user. Used by the API authentication handler.</summary>
public interface ISessionAuthenticator
{
    /// <summary>Null when the token is unknown, the session is revoked, or the user can no longer sign in.</summary>
    Task<AuthenticatedSession?> AuthenticateAsync(string token, CancellationToken ct);
}

public sealed class SessionAuthenticator(ISessionRepository sessions, IUserRepository users, ITokenService tokens, TimeProvider clock,
    IUnitOfWork uow, IdentitySecurityOptions options) : ISessionAuthenticator
{
    private static readonly TimeSpan TouchInterval = TimeSpan.FromHours(1);

    public async Task<AuthenticatedSession?> AuthenticateAsync(string token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 200) return null;
        var session = await sessions.GetByTokenHashAsync(tokens.HashToken(token), ct);
        var now = clock.GetUtcNow().UtcDateTime;
        if (session is null || !session.IsActive(now)) return null;
        var user = await users.GetByIdAsync(session.UserId, UserIncludes.None, ct);
        // Deactivation or closing the administrative gate takes effect immediately, even for sessions that are still open.
        if (user is not { CanSignIn: true }) return null;
        // Sliding expiry: a use moves the expiry forward. Written at most once an hour so reads stay cheap.
        if (now - session.LastUsedAt >= TouchInterval)
        {
            session.Touch(now, options.SessionTimeout(session.ClientType));
            await uow.SaveChangesAsync(ct);
        }
        return new AuthenticatedSession(session.Id, user.Id, user.UserType.ToString());
    }
}
