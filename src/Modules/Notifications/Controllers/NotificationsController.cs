using Lms.Modules.Notifications.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Notifications.Controllers;

/// <summary>In-app notification list and read/unread state endpoints.</summary>
[Route("api/notifications")]
public sealed class NotificationsController(
    INotificationsApi notifications) : NotificationsControllerBase
{
    /// <summary>
    /// Lists the current user's notifications, newest first. Use
    /// <c>?unread=true</c> to return only unread notifications.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<NotificationsListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> GetNotifications(
        bool? unread,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (userId == Guid.Empty)
        {
            return Unauthorized();
        }

        var result = await notifications.GetNotificationsAsync(
            userId,
            unread,
            page,
            pageSize,
            cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error);
    }

    /// <summary>Marks a single notification as read. Owners only.</summary>
    [HttpPut("{notificationId:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkAsRead(
        Guid notificationId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (userId == Guid.Empty)
        {
            return Unauthorized();
        }

        var result = await notifications.MarkAsReadAsync(userId, notificationId, cancellationToken);
        return result.IsSuccess ? NoContent() : ProblemFor(result.Error);
    }

    /// <summary>Marks all of the current user's notifications as read.</summary>
    [HttpPut("read-all")]
    [ProducesResponseType<int>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (userId == Guid.Empty)
        {
            return Unauthorized();
        }

        var result = await notifications.MarkAllAsReadAsync(userId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error);
    }
}
