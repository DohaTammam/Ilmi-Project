using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.UsersIdentity.Domain.Entities;

/// <summary>
/// users.user_settings: language and email consents. A missing row means all defaults. Account and security emails are always sent;
/// marketing emails and the newsletter only with the user's opt-in (both off by default). Accessibility modes are a Frontend concern.
/// The table has no *_by columns: the audit interceptor only fills the timestamps.
/// </summary>
public sealed class UserSettings : IAuditable
{
    private UserSettings() { }

    public Guid UserId { get; private set; }
    public Language Language { get; private set; }
    public bool MarketingEmailsOptIn { get; private set; }
    public bool NewsletterOptIn { get; private set; }
    public DateTime CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime UpdatedOn { get; set; }
    public Guid? UpdatedBy { get; set; }
    public byte[] RowVersion { get; private set; } = [];

    public static UserSettings CreateDefault(Guid userId, Language language, DateTime now, bool newsletterOptIn = false, bool marketingEmailsOptIn = false) =>
        new() { UserId = userId, Language = language, NewsletterOptIn = newsletterOptIn, MarketingEmailsOptIn = marketingEmailsOptIn, CreatedAt = now, UpdatedOn = now };

    public void Update(Language language, bool marketingEmailsOptIn, bool newsletterOptIn)
    {
        Language = language;
        MarketingEmailsOptIn = marketingEmailsOptIn;
        NewsletterOptIn = newsletterOptIn;
    }
}
