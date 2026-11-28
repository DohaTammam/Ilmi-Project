namespace Ilmi.Modules.Cms.Domain.Enums;

/// <summary>Language of a translation or page copy. Stored as char(2): 'ar' or 'en'.</summary>
public enum Locale { Ar, En }

/// <summary>Level in the exhibition tree. Provisional until the CMS model is confirmed.</summary>
public enum NodeType { Wing, Gallery, Cluster }

public enum UpdateType { News, Announcement }

public enum DevicePlatform { iOS, Android }
