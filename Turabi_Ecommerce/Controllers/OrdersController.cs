using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Turabi_Ecommerce.Application.Features.Orders.Cancel.Commands;
using Turabi_Ecommerce.Application.Features.Orders.Get.Queries;
using Turabi_Ecommerce.Application.Features.Orders.GetById.Queries;
using Turabi_Ecommerce.Application.Features.Orders.GetStatuses.Queries;
using Turabi_Ecommerce.Application.Features.Orders.MarkAsRead.Commands;
using Turabi_Ecommerce.Application.Features.Orders.UpdateStatus.Commands;

namespace Turabi_Ecommerce.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly IMediator _mediator;

    public OrdersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Authorize(Roles = "Customer")]
    [HttpGet]
    public async Task<IActionResult> GetOrders(
        [FromQuery] GetOrdersQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            query, cancellationToken);

        return Ok(result);
    }

    [Authorize(Roles = "Customer")]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetOrderById(
        [FromRoute] int id,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
            return BadRequest("Invalid order ID.");

        var query = new GetOrderByIdQuery
        {
            Id = id
        };

        var result = await _mediator.Send(
            query, cancellationToken);

        if (result == null)
            return NotFound("Order not found.");

        return Ok(result);
    }

    [Authorize(Roles = "Customer")]
    [HttpPost("cancel/{id:int}")]
    public async Task<IActionResult> CancelOrder(
        [FromRoute] int id,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
            return BadRequest("Invalid order ID.");

        var command = new CancelOrderCommand
        {
            Id = id
        };

        var result = await _mediator.Send(
            command, cancellationToken);

        return result.Success
            ? Ok(result)
            : BadRequest(result);
    }

    [HttpPost("update-status/{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateOrderStatus(
        [FromRoute] int id,
        [FromBody] UpdateOrderStatusCommand command,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
            return BadRequest("Invalid order ID.");

        command.Id = id;

        var result = await _mediator.Send(
            command, cancellationToken);

        return result.Success
            ? Ok(result)
            : BadRequest(result);
    }
    [HttpPost("admin/{id:int}/read")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> MarkRead([FromRoute] int id, CancellationToken cancellationToken)
        => await _mediator.Send(new MarkOrderReadCommand(id), cancellationToken) ? NoContent() : NotFound();

    [Authorize(Roles = "Admin,Customer")]
    [HttpGet("statuses")]
    public async Task<IActionResult> GetOrderStatuses(CancellationToken ct)
        => Ok(await _mediator.Send(new GetOrderStatusesQuery(), ct));

    [HttpGet("admin/{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAdminOrder([FromRoute] int id, CancellationToken cancellationToken)
    {
        var order = await _mediator.Send(new GetOrderByIdQuery { Id = id, IncludeOtherCustomers = true }, cancellationToken);
        return order is null ? NotFound() : Ok(order);
    }

    [HttpGet("admin/all")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAllOrders(
        [FromQuery] GetAllOrdersQuery query,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _mediator.Send(query, cancellationToken));
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            return StatusCode(StatusCodes.Status499ClientClosedRequest);
        }
    }
}
