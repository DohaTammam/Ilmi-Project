using System.Security.Cryptography;
using Ilmi.Modules.Cms.Application;
using Ilmi.Modules.Cms.Infrastructure;
using Ilmi.Modules.Cms.Presentation;
using Ilmi.Modules.Family.Application;
using Ilmi.Modules.Family.Infrastructure;
using Ilmi.Modules.Family.Presentation;
using Ilmi.Modules.Notifications.Application;
using Ilmi.Modules.Notifications.Infrastructure;
using Ilmi.Modules.Notifications.Infrastructure.ExternalServices;
using Ilmi.Modules.Notifications.Presentation;
using Ilmi.Modules.Platform.Application;
using Ilmi.Modules.Platform.Infrastructure;
using Ilmi.Modules.Platform.Presentation;
using Ilmi.Modules.Support.Application;
using Ilmi.Modules.Support.Infrastructure;
using Ilmi.Modules.Support.Presentation;
using Ilmi.Modules.UsersIdentity.Application;
using Ilmi.Modules.UsersIdentity.Infrastructure;
using Ilmi.Modules.UsersIdentity.Infrastructure.ExternalServices;
using Ilmi.Modules.UsersIdentity.Presentation;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// ---- Users & Identity ---------------------------------------------------------------------------------------------
// Secrets and the connection string come from user-secrets or environment variables, never from committed files:
//   ConnectionStrings:UsersIdentity, UsersIdentity:Crypto:OtpHmacKey, UsersIdentity:Crypto:PayloadEncryptionKey (Base64, 32 bytes)
var connectionString = config.GetConnectionString("UsersIdentity")
    ?? throw new InvalidOperationException("ConnectionStrings:UsersIdentity is not configured. Use user-secrets or an environment variable.");
var crypto = config.GetSection("UsersIdentity:Crypto").Get<IdentityCryptoOptions>() ?? new IdentityCryptoOptions();
if (builder.Environment.IsDevelopment())
{
    // Development convenience only: missing keys become random per-process keys (pending OTPs do not survive a restart).
    crypto.OtpHmacKey ??= Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    crypto.PayloadEncryptionKey ??= Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
}
var security = config.GetSection("UsersIdentity:Security").Get<IdentitySecurityOptions>() ?? new IdentitySecurityOptions();
// Email delivery over SMTP. Non-secret defaults are in appsettings.json. In user-secrets or environment variables:
//   UsersIdentity:Email:Smtp:Host, :Port, :Security, :FromAddress, and the secrets :Username and :Password.
//   Empty Host = not configured (sending answers HTTP 503).
var smtp = config.GetSection("UsersIdentity:Email:Smtp").Get<SmtpEmailOptions>();

builder.Services.AddUsersIdentityApplication(security);
builder.Services.AddUsersIdentityInfrastructure(connectionString, crypto, security, smtp);
builder.Services.AddUsersIdentityPresentation();

// ---- Other modules' persistence. One database, one schema per module. Each module may use its own connection string
// (ConnectionStrings:Platform, :Notifications, :Family, :Cms, :Support); without one, the Users & Identity connection is used.
builder.Services.AddPlatformInfrastructure(config.GetConnectionString("Platform") ?? connectionString);
// Notifications:Crypto:PayloadEncryptionKey (Base64, 32 bytes) encrypts the email outbox payloads; a secret like the Users keys.
var notificationsCrypto = config.GetSection("Notifications:Crypto").Get<NotificationsCryptoOptions>() ?? new NotificationsCryptoOptions();
if (builder.Environment.IsDevelopment())
    notificationsCrypto.PayloadEncryptionKey ??= Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));   // pending deliveries do not survive a restart
builder.Services.AddNotificationsInfrastructure(config.GetConnectionString("Notifications") ?? connectionString, notificationsCrypto);
builder.Services.AddFamilyInfrastructure(config.GetConnectionString("Family") ?? connectionString);
builder.Services.AddCmsInfrastructure(config.GetConnectionString("Cms") ?? connectionString);
builder.Services.AddSupportInfrastructure(config.GetConnectionString("Support") ?? connectionString);

// ---- Use cases and APIs of Platform (country lookup, settings contract) and Support (Contact Us).
builder.Services.AddPlatformApplication();
builder.Services.AddPlatformPresentation();
builder.Services.AddSupportApplication();
builder.Services.AddSupportPresentation();
// Notifications: the in-app notification centre (UC020) and the INotificationPublisher contract (outbox, no sender yet).
builder.Services.AddNotificationsApplication();
builder.Services.AddNotificationsPresentation();
// Cms: read APIs over the local CMS cache (pages, Explore, Updates, events) and mobile onboarding. No sync job yet (Q26/Q2).
builder.Services.AddCmsApplication();
builder.Services.AddCmsPresentation();
// Family: Add Dependent (UC013) and the family list. Uses the Users & Identity and Notifications Contracts.
builder.Services.AddFamilyApplication();
builder.Services.AddFamilyPresentation();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.AddSecurityDefinition("session", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer", Description = "Session token returned by the login endpoints."
    });
});

var app = builder.Build();

app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program;
