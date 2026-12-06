using System.Security.Cryptography;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.UsersIdentity.Domain.Entities;

/// <summary>
/// A revocable server-side session. Only a hash of the refresh token is stored. The session slides: every use moves
/// <see cref="ExpiresAt"/> forward to <c>last_used_at + timeout</c> (session.web_timeout_seconds / session.mobile_timeout_seconds, default one year).
/// </summary>
public sealed class UserSession
{
    private UserSession() { }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    /// <summary>The client the request said it came from. Null when the sign-in endpoint does not take a client type (password login, Google/Apple).</summary>
    public ClientType? ClientType { get; private set; }
    public string? DeviceId { get; private set; }
    public byte[] RefreshTokenHash { get; private set; } = [];
    public DateTime IssuedAt { get; private set; }
    /// <summary>Last refresh; the basis of the sliding expiry.</summary>
    public DateTime LastUsedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public SessionRevokedReason? RevokedReason { get; private set; }

    public static UserSession Create(Guid userId, ClientType? clientType, string? deviceId, byte[] tokenHash, DateTime now, TimeSpan timeout) =>
        new() { Id = SequentialGuid.Create(), UserId = userId, ClientType = clientType, DeviceId = deviceId, RefreshTokenHash = tokenHash, IssuedAt = now, LastUsedAt = now, ExpiresAt = now + timeout };

    public bool IsActive(DateTime now) => RevokedAt is null && ExpiresAt > now;

    /// <summary>Idempotent: revoking a revoked session keeps the original reason and time.</summary>
    public void Revoke(SessionRevokedReason reason, DateTime now)
    {
        if (RevokedAt is not null) return;
        RevokedAt = now;
        RevokedReason = reason;
    }

    /// <summary>Sliding expiry: a use moves the expiry forward.</summary>
    public void Touch(DateTime now, TimeSpan timeout) { LastUsedAt = now; ExpiresAt = now + timeout; }
}

public static class KeyAlgorithms
{
    /// <summary>ECDSA over P-256 with SHA-256; the public key is a DER SubjectPublicKeyInfo.</summary>
    public const string Es256 = "ES256";
}

/// <summary>
/// Device-bound Quick Login. The Device PIN belongs to the operating system: this module never receives or stores it,
/// stores no app-level passcode and no biometric data. It stores only the device's PUBLIC key; sign-in proves possession
/// of the private key by signing a one-time server challenge. Each enable creates a new row, so history is kept.
/// </summary>
public sealed class QuickLoginRegistration
{
    private QuickLoginRegistration() { }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string DeviceId { get; private set; } = "";
    public DevicePlatform Platform { get; private set; }
    public byte[] PublicKey { get; private set; } = [];
    public string KeyAlgorithm { get; private set; } = KeyAlgorithms.Es256;
    /// <summary>SHA-256 of <see cref="PublicKey"/>.</summary>
    public byte[] KeyFingerprint { get; private set; } = [];
    public byte[]? ChallengeNonce { get; private set; }
    public DateTime? ChallengeExpiresAt { get; private set; }
    public bool IsEnabled { get; private set; }
    public DateTime EnabledAt { get; private set; }
    public DateTime? LastUsedAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public QuickLoginRevokedReason? RevokedReason { get; private set; }

    public static QuickLoginRegistration Register(Guid userId, string deviceId, DevicePlatform platform, byte[] publicKey, string keyAlgorithm, DateTime now) => new()
    {
        Id = SequentialGuid.Create(), UserId = userId, DeviceId = deviceId, Platform = platform, PublicKey = publicKey,
        KeyAlgorithm = keyAlgorithm, KeyFingerprint = SHA256.HashData(publicKey), IsEnabled = true, EnabledAt = now
    };

    public void Disable(QuickLoginRevokedReason reason, DateTime now)
    {
        if (!IsEnabled) return;
        IsEnabled = false;
        RevokedAt = now;
        RevokedReason = reason;
        ChallengeNonce = null;
        ChallengeExpiresAt = null;
    }

    /// <summary>Replaces any outstanding challenge. One challenge per registration; it is single use.</summary>
    public void IssueChallenge(byte[] nonce, DateTime expiresAt)
    {
        ChallengeNonce = nonce;
        ChallengeExpiresAt = expiresAt;
    }

    public void MarkUsed(DateTime now) => LastUsedAt = now;
}

/// <summary>
/// Append-only login log. The email is stored masked (s***@gmail.com). The IP address column exists but stays empty until the
/// logging policy (Q16) says whether it may be stored.
/// </summary>
public sealed class LoginAudit : IAppendOnly
{
    private LoginAudit() { }

    public long Id { get; private set; }
    public Guid? UserId { get; private set; }
    public LoginMethod LoginMethod { get; private set; }
    public LoginOutcome Outcome { get; private set; }
    public string? EmailMasked { get; private set; }
    /// <summary>Null when the sign-in endpoint does not take a client type.</summary>
    public ClientType? ClientType { get; private set; }
    public string? DeviceId { get; private set; }
    public string? IpAddress { get; private set; }
    public DateTime OccurredAt { get; private set; }

    public static LoginAudit Record(Guid? userId, LoginMethod method, LoginOutcome outcome, ClientType? clientType, string? deviceId, DateTime now,
        string? email = null) =>
        new() { UserId = userId, LoginMethod = method, Outcome = outcome, ClientType = clientType, DeviceId = deviceId, OccurredAt = now,
                EmailMasked = email is null ? null : MaskEmail(email) };

    /// <summary>"sara@gmail.com" becomes "s***@gmail.com".</summary>
    public static string MaskEmail(string email)
    {
        var trimmed = email.Trim();
        var at = trimmed.IndexOf('@');
        if (at <= 0) return "***";
        return trimmed[0] + "***" + trimmed[at..];
    }
}
