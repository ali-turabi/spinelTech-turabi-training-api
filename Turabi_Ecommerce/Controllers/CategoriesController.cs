using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Turabi_Ecommerce.Application.Features.Categories.Add.Commands;
using Turabi_Ecommerce.Application.Features.Categories.Delete.Commands;
using Turabi_Ecommerce.Application.Features.Categories.GetAll.Queries;

namespace Turabi_Ecommerce.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController : ControllerBase
{
    private readonly IMediator _mediator;

    public CategoriesController(IMediator mediator)
    {
        _mediator = mediator;
    }
    [Authorize(Roles = "Admin")]
    [HttpPost("add")]
    public async Task<IActionResult> AddCategory(
        [FromBody] AddCategoryCommand command,
        CancellationToken cancellationToken)
    {
        command.Id = 0;

        var result = await _mediator.Send(
            command,
            cancellationToken);

        return result.Success ? Ok(result) : BadRequest(result);
    }
    [Authorize(Roles = "Admin")]
    [HttpPost("add/{id:int}")]
    public async Task<IActionResult> UpdateCategory(
        [FromRoute] int id,
        [FromBody] AddCategoryCommand command,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                Success = false,
                Message = "Category Id must be greater than zero."
            });
        }
        command.Id = id;

        var result = await _mediator.Send(
            command,
            cancellationToken);

        return result.Success ? Ok(result) : BadRequest(result);
    }
    [HttpGet]
    public async Task<IActionResult> GetCategories(
        [FromQuery] GetCategoriesQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            query,
            cancellationToken);

        return Ok(result);
    }
    [Authorize(Roles = "Admin")]
    [HttpPost("delete")]
    public async Task<IActionResult> DeleteCategory(
        [FromBody] DeleteCategoryCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            command,
            cancellationToken);

        return result.Success ? Ok(result) : BadRequest(result);
    }
}
