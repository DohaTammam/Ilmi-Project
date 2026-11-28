namespace Ilmi.Modules.Family.Domain.Enums;

public enum LinkStatus { Active, Unlinked }

/// <summary>How the link was made: the Parent created the account, scanned the QR code, or typed the code.</summary>
public enum LinkMethod { Created, QrScan, ManualCode }

public enum UnlinkReason { GuardianUnlinked, SelfUnlinked }
