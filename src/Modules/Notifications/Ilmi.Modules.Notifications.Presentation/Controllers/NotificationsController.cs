using Ilmi.Modules.Notifications.Application.Commands.Notifications;
using Ilmi.Modules.Notifications.Application.Dtos;
using Ilmi.Modules.Notifications.Application.Queries.Notifications;
using Ilmi.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ilmi.Modules.Notifications.Presentation.Controllers;

/// <summary>
/// The signed-in user's in-app notification centre (UC020). Every action works only on the caller's own notifications; another user's,
/// a deleted or an unknown notification answers 404.
/// </summary>
[ApiController]
[Route("api/notifications")]
[Produces("application/json")]
[Authorize(AuthenticationSchemes = NotificationsAuthentication.SessionScheme)]
public sealed class NotificationsController : ControllerBase
{
    /// <summary>The caller's notifications, newest first. <c>page</c> starts at 1; <c>pageSize</c> 1-100 (default 20).</summary>
    [HttpGet]
    [ProducesResponseType<NotificationPageDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNotifications(
        [FromServices] IQueryHandler<GetMyNotificationsQuery, NotificationPageDto> handler, CancellationToken ct,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        (await handler.HandleAsync(new GetMyNotificationsQuery(page, pageSize), ct)).ToActionResult(this);

    /// <summary>The badge counter: unread notifications that are not deleted.</summary>
    [HttpGet("unread-count")]
    [ProducesResponseType<UnreadCountDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnreadCount(
        [FromServices] IQueryHandler<GetUnreadCountQuery, UnreadCountDto> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new GetUnreadCountQuery(), ct)).ToActionResult(this);

    /// <summary>Marks one notification read (opening it). Idempotent.</summary>
    [HttpPost("{id:long}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkRead(long id,
        [FromServices] ICommandHandler<MarkNotificationReadCommand, Unit> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new MarkNotificationReadCommand(id), ct)).ToNoContent(this);

    /// <summary>Delete: removes one notification from the list (soft delete).</summary>
    [HttpDelete("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long id,
        [FromServices] ICommandHandler<DeleteNotificationCommand, Unit> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new DeleteNotificationCommand(id), ct)).ToNoContent(this);

    /// <summary>Clear All: removes every notification from the caller's list (soft delete).</summary>
    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ClearAll(
        [FromServices] ICommandHandler<ClearAllNotificationsCommand, Unit> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new ClearAllNotificationsCommand(), ct)).ToNoContent(this);
}
