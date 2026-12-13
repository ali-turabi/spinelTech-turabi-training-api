using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Turabi_Ecommerce.Application.Features.Notifications.Get.Queries;
using Turabi_Ecommerce.Application.Features.Notifications.GetUnreadCount.Queries;
using Turabi_Ecommerce.Application.Features.Notifications.MarkAsRead.Commands;

namespace Turabi_Ecommerce.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize(Roles = "Admin,Customer")]
public sealed class NotificationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public NotificationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] GetNotifications query, CancellationToken ct)
        => Ok(await _mediator.Send(query, ct));

    [HttpGet("recent")]
    public async Task<IActionResult> Recent(CancellationToken ct)
        => Ok(await _mediator.Send(new GetNotifications { PageSize = 10 }, ct));

    [HttpGet("unread-count")]
    public async Task<IActionResult> Unread(CancellationToken ct)
        => Ok(await _mediator.Send(new GetUnreadNotifications(), ct));

    [HttpPost("{id:int}/read")]
    public async Task<IActionResult> Read(int id, CancellationToken ct)
    {
        var response = await _mediator.Send(new ReadNotifications(id), ct);
        return response.Success ? Ok(response) : NotFound(response);
    }

}
