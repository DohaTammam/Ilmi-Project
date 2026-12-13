using FluentValidation;
using Ilmi.Modules.Notifications.Application.Abstractions;
using Ilmi.Modules.Notifications.Application.Common;
using Ilmi.Modules.Notifications.Application.Dtos;
using Ilmi.SharedKernel.Application;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Notifications.Application.Queries.Notifications;

// ============================================================ the notification centre (UC020)
/// <summary>The caller's notifications, newest first, without deleted ones. Page from 1; 20 per page by default, at most 100.</summary>
public sealed record GetMyNotificationsQuery(int Page = 1, int PageSize = 20) : IQuery<NotificationPageDto>;

public sealed class GetMyNotificationsValidator : AbstractValidator<GetMyNotificationsQuery>
{
    public const int MaxPageSize = 100;

    public GetMyNotificationsValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("The page starts at 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize).WithMessage($"The page size must be 1 to {MaxPageSize}.");
    }
}

public sealed class GetMyNotificationsHandler(
    IValidator<GetMyNotificationsQuery> validator, ICurrentUser current, INotificationRepository notifications, INotificationTemplateRepository templates)
    : IQueryHandler<GetMyNotificationsQuery, NotificationPageDto>
{
    public async Task<Result<NotificationPageDto>> HandleAsync(GetMyNotificationsQuery q, CancellationToken ct)
    {
        if (await validator.CheckAsync(q, ct) is { } invalid) return invalid;
        if (current.UserId is not { } userId) return NotificationErrors.Unauthenticated;
        var categories = (await templates.GetAllAsync(ct)).ToDictionary(t => t.Code, t => t.Category.ToString());
        var items = await notifications.ListVisibleAsync(userId, (q.Page - 1) * q.PageSize, q.PageSize, ct);
        var total = await notifications.CountVisibleAsync(userId, ct);
        return new NotificationPageDto(items.Select(n => n.ToDto(categories.GetValueOrDefault(n.TemplateCode, ""))).ToList(), q.Page, q.PageSize, total);
    }
}

/// <summary>The badge counter: the caller's unread notifications that are not deleted.</summary>
public sealed record GetUnreadCountQuery : IQuery<UnreadCountDto>;

public sealed class GetUnreadCountHandler(ICurrentUser current, INotificationRepository notifications) : IQueryHandler<GetUnreadCountQuery, UnreadCountDto>
{
    public async Task<Result<UnreadCountDto>> HandleAsync(GetUnreadCountQuery q, CancellationToken ct)
    {
        if (current.UserId is not { } userId) return NotificationErrors.Unauthenticated;
        return new UnreadCountDto(await notifications.CountUnreadAsync(userId, ct));
    }
}
