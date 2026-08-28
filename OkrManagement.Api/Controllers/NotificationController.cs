using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OkrManagement.Business.Abstract;
using OkrManagement.Common.Security;
using OkrManagement.ViewModel.Notification;

namespace OkrManagement.Api.Controllers
{
    /// <summary>
    /// A notification belongs to one person. Every action here works on the
    /// caller's own, so no endpoint takes a user id.
    /// </summary>
    [ApiController]
    public class NotificationController : BaseController
    {
        private readonly INotificationService _notificationService;

        public NotificationController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<NotificationViewModel>))]
        [HttpGet]
        public async Task<IActionResult> GetMyNotifications([FromQuery] bool unreadOnly = false, [FromQuery] int take = 50)
        {
            var result = await _notificationService.GetMineAsync(unreadOnly, take);

            return HandleData(result);
        }

        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(int))]
        [HttpGet("unread-count")]
        public async Task<IActionResult> GetMyUnreadCount()
        {
            var result = await _notificationService.GetMyUnreadCountAsync();

            return HandleData(result);
        }

        [HttpPost("{id}/read")]
        public async Task<IActionResult> MarkAsRead([FromRoute] int id)
        {
            var result = await _notificationService.MarkAsReadAsync(id);

            return HandleResult(result);
        }

        [HttpPost("read-all")]
        public async Task<IActionResult> MarkAllAsRead()
        {
            var result = await _notificationService.MarkAllAsReadAsync();

            return HandleResult(result);
        }

        /// <summary>
        /// Files notifications for key results nearing their target date. Runs on a
        /// daily timer as well; exposed so it can be triggered without waiting.
        /// </summary>
        [HttpPost("scan-due")]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> ScanDueKeyResults([FromQuery] int withinDays = 7)
        {
            var created = await _notificationService.GenerateDueSoonNotificationsAsync(withinDays);

            return Ok(new { created });
        }
    }
}
