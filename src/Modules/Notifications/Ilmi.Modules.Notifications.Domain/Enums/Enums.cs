namespace Ilmi.Modules.Notifications.Domain.Enums;

/// <summary>Account and Security messages are always sent; Marketing and Newsletter only when the user opted in.</summary>
public enum TemplateCategory { Account, Security, Marketing, Newsletter }

public enum DeliveryChannel { Email, Sms, Push }

public enum DeliveryStatus { Pending, Sent, Failed }

public enum DevicePlatform { iOS, Android }
