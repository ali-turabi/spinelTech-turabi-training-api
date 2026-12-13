using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Turabi_Ecommerce.Application.Features.Products.Add.Commands;
using Turabi_Ecommerce.Application.Features.Products.Delete.Commands;
using Turabi_Ecommerce.Application.Features.Products.Get.Queries;
using Turabi_Ecommerce.Application.Features.Products.GetById.Queries;

namespace Turabi_Ecommerce.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ProductsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [AllowAnonymous]
    [HttpGet("~/api/catalog")]
    public async Task<IActionResult> GetCatalog(
        [FromQuery] GetProductsQuery query,
        CancellationToken cancellationToken)
    {
        query.LimitToStorefront();
        return Ok(await _mediator.Send(query, cancellationToken));
    }
    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> GetProducts(
        [FromQuery] GetProductsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            query,
            cancellationToken);

        return Ok(result);
    }
    [Authorize(Roles = "Admin")]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetProductById(
        [FromRoute] int id,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest("Invalid product ID.");
        }

        var result = await _mediator.Send(
            new GetProductByIdQuery { Id = id },
            cancellationToken);

        if (result == null)
        {
            return NotFound("Product not found.");
        }

        return Ok(result);
    }
    [Authorize(Roles = "Admin")]
    [HttpPost("add")]
    public async Task<IActionResult> CreateProduct(
        [FromBody] AddProductCommand command,
        CancellationToken cancellationToken)
    {
        command.Id = 0;

        var result = await _mediator.Send(
            command,
            cancellationToken);

        return result.Success
            ? Ok(result)
            : BadRequest(result);
    }
    [Authorize(Roles = "Admin")]
    [HttpPost("add/{id:int}")]
    public async Task<IActionResult> UpdateProduct(
        [FromRoute] int id,
        [FromBody] AddProductCommand command,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest("Invalid product ID.");
        }

        command.Id = id;

        var result = await _mediator.Send(
            command,
            cancellationToken);

        return result.Success
            ? Ok(result)
            : BadRequest(result);
    }
    [Authorize(Roles = "Admin")]
    [HttpPost("delete/{id:int}")]
    public async Task<IActionResult> DeleteProduct(
        [FromRoute] int id,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest("Invalid product ID.");
        }

        var result = await _mediator.Send(
            new DeleteProductCommand { Id = id },
            cancellationToken);

        return result.Success
            ? Ok(result)
            : BadRequest(result);
    }
}
