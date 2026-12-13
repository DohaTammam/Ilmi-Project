namespace Ilmi.Modules.Notifications.Domain;

/// <summary>The SRS messages MSG001-MSG005 (docs/db-final/db-seed-data.md 3.1). The ar/en texts live in application resources, not here.</summary>
public static class TemplateCodes
{
    /// <summary>Self-registration completed (UC002). Parameters: User_Name, User_Email; secret: Generated_Password.</summary>
    public const string RegistrationCompleted = "MSG001";
    /// <summary>Password changed or reset (UC008, Forgot Password). No parameters.</summary>
    public const string PasswordChanged = "MSG002";
    /// <summary>Dependent account created by a Parent (UC013). Parameters: User_Name, User_Email; secret: Generated_Password.</summary>
    public const string DependentCreated = "MSG003";
    /// <summary>Account linked to a parent (UC014). No parameters.</summary>
    public const string AccountLinked = "MSG004";
    /// <summary>Dependent self-unlinked; sent to the former parents (UC016). Parameters: Parent_Name, Dependent_Name.</summary>
    public const string DependentSelfUnlinked = "MSG005";
}
