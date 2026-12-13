namespace Ilmi.Modules.Notifications.Domain.ValueObjects;

/// <summary>The partly hidden recipient kept in clear text for support screens; the real address is only in the encrypted payload.</summary>
public static class RecipientMask
{
    /// <summary>"sara@gmail.com" becomes "s***@gmail.com" (the same masking as the login audit).</summary>
    public static string Email(string email)
    {
        var trimmed = email.Trim();
        var at = trimmed.IndexOf('@');
        if (at <= 0) return "***";
        return trimmed[0] + "***" + trimmed[at..];
    }
}
