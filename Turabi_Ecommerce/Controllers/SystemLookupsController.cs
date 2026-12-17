using Turabi_Ecommerce.Application.Common.Services;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Turabi_Ecommerce.Application.Features.SystemLookups.Add.Commands;
using Turabi_Ecommerce.Application.Features.SystemLookups.Get.Queries;

namespace Turabi_Ecommerce.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/system-lookups")]
public class SystemLookupsController : ControllerBase
{
    private readonly IMediator _mediator;

    public SystemLookupsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [AllowAnonymous]
    [HttpGet("toast-templates")]
    public async Task<IActionResult> ToastTemplates(CancellationToken ct)
        => Ok(await _mediator.Send(new GetToastTemplates(), ct));

    [HttpPost("add/{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] AddSystemLookupCommand command, CancellationToken ct)
    {
        if (id <= 0) return BadRequest("Invalid lookup ID.");
        command.Id = id;
        var result = await _mediator.Send(command, ct);
        return result.Success ? Ok(result) : BadRequest(result);
    }
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] GetAllSystemLookupsQuery query, CancellationToken ct)
        => Ok(await _mediator.Send(query, ct));
}
