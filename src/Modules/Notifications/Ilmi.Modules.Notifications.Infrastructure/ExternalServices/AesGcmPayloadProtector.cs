using System.Security.Cryptography;
using Ilmi.Modules.Notifications.Application.Abstractions;

namespace Ilmi.Modules.Notifications.Infrastructure.ExternalServices;

/// <summary>
/// <c>Notifications:Crypto</c>. The key is a secret: user-secrets or the environment variable
/// <c>Notifications__Crypto__PayloadEncryptionKey</c>, never a committed file.
/// </summary>
public sealed class NotificationsCryptoOptions
{
    /// <summary>Base64, exactly 32 bytes. Key of the AES-GCM encryption of outbox payloads.</summary>
    public string? PayloadEncryptionKey { get; set; }

    internal byte[] RequirePayloadKey()
    {
        if (string.IsNullOrWhiteSpace(PayloadEncryptionKey))
            throw new InvalidOperationException("Notifications:Crypto:PayloadEncryptionKey is not configured. Set it with user-secrets or an environment variable.");
        byte[] key;
        try { key = Convert.FromBase64String(PayloadEncryptionKey); }
        catch (FormatException) { throw new InvalidOperationException("Notifications:Crypto:PayloadEncryptionKey must be Base64."); }
        return key.Length == 32 ? key : throw new InvalidOperationException("Notifications:Crypto:PayloadEncryptionKey must be exactly 32 bytes (Base64).");
    }
}

/// <summary>AES-256-GCM. Output layout: nonce (12) | tag (16) | ciphertext.</summary>
public sealed class AesGcmPayloadProtector(NotificationsCryptoOptions crypto) : IPayloadProtector
{
    private readonly byte[] _key = crypto.RequirePayloadKey();

    public byte[] Protect(byte[] plaintext)
    {
        var nonce = RandomNumberGenerator.GetBytes(12);
        var tag = new byte[16];
        var cipher = new byte[plaintext.Length];
        using var aes = new AesGcm(_key, 16);
        aes.Encrypt(nonce, plaintext, cipher, tag);
        return [.. nonce, .. tag, .. cipher];
    }

    public byte[] Unprotect(byte[] data)
    {
        if (data.Length < 28) throw new CryptographicException("The protected payload is too short.");
        var plain = new byte[data.Length - 28];
        using var aes = new AesGcm(_key, 16);
        aes.Decrypt(data.AsSpan(0, 12), data.AsSpan(28), data.AsSpan(12, 16), plain);
        return plain;
    }
}
