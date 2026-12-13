using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Turabi_Ecommerce.Application.Features.Cart.Add.Commands;
using Turabi_Ecommerce.Application.Features.Cart.Checkout.Commands;
using Turabi_Ecommerce.Application.Features.Cart.Delete.Commands;
using Turabi_Ecommerce.Application.Features.Cart.Get.Queries;

namespace Turabi_Ecommerce.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Customer")]
public class CartController : ControllerBase
{
    private readonly IMediator _mediator;

    public CartController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("add")]
    public async Task<IActionResult> AddToCart(
        [FromBody] AddToCartCommand command,
        CancellationToken cancellationToken)
    {
        command.Id = 0;

        var result = await _mediator.Send(
            command, cancellationToken);

        return result.Success
            ? Ok(result)
            : BadRequest(result);
    }

    [HttpPost("add/{id:int}")]
    public async Task<IActionResult> EditCartItem(
        [FromRoute] int id,
        [FromBody] AddToCartCommand command,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
            return BadRequest("Invalid cart item ID.");

        command.Id = id;

        var result = await _mediator.Send(
            command, cancellationToken);

        return result.Success
            ? Ok(result)
            : BadRequest(result);
    }

    [HttpPost("{id:int}/delete")]
    public async Task<IActionResult> Remove(int id, CancellationToken ct)
    {
        var result = await _mediator.Send(new RemoveCartItem(id), ct);
        return result.Success ? Ok(result) : NotFound(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetCart(
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetCartQuery(),
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("checkout")]
    public async Task<IActionResult> Checkout(
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new CheckoutCommand(),
            cancellationToken);

        return result.Success
            ? Ok(result)
            : BadRequest(result);
    }
}
