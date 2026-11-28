namespace Ilmi.Modules.Cms.Domain.Entities;

/// <summary>Columns shared by every cached CMS item (spec 5.0). The sync job writes them; the apps only read.</summary>
public abstract class CacheEntity
{
    /// <summary>SHA-256 (hex) of the item's content. An unchanged hash lets the sync skip the row.</summary>
    public string SourceHash { get; protected set; } = "";
    /// <summary>False when the item disappeared from the CMS (it is never deleted).</summary>
    public bool IsPublished { get; protected set; }
    public DateTime? SourceUpdatedAt { get; protected set; }
    public DateTime FetchedAt { get; protected set; }

    protected void SetCache(string sourceHash, bool isPublished, DateTime? sourceUpdatedAt, DateTime fetchedAt)
    {
        SourceHash = sourceHash; IsPublished = isPublished; SourceUpdatedAt = sourceUpdatedAt; FetchedAt = fetchedAt;
    }
}
