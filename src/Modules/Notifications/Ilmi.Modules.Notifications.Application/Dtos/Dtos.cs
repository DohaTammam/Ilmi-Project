using System.Text.Json;
using Ilmi.Modules.Notifications.Domain.Entities;

namespace Ilmi.Modules.Notifications.Application.Dtos;

/// <summary>
/// An item of the in-app notification centre. The app picks the text for <c>TemplateCode</c> in the user's language from its resources
/// and fills it with <c>Parameters</c>.
/// </summary>
/// <param name="Category">Account | Security | Marketing | Newsletter.</param>
public sealed record NotificationDto(
    long Id, string TemplateCode, string Category, IReadOnlyDictionary<string, string>? Parameters, bool IsRead, DateTime? ReadAt, DateTime CreatedAt);

/// <summary>One page of the notification list, newest first.</summary>
public sealed record NotificationPageDto(IReadOnlyList<NotificationDto> Items, int Page, int PageSize, int TotalCount);

/// <summary>The badge counter: unread, not deleted.</summary>
public sealed record UnreadCountDto(int Count);

public static class Mapping
{
    public static NotificationDto ToDto(this Notification n, string category) =>
        new(n.Id, n.TemplateCode, category,
            n.ParametersJson is null ? null : JsonSerializer.Deserialize<Dictionary<string, string>>(n.ParametersJson),
            n.IsRead, n.ReadAt, n.CreatedAt);
}
