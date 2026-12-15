using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Turabi_Ecommerce.Application.Features.Account.Login.Commands;
using Turabi_Ecommerce.Application.Features.Account.Logout.Commands;
using Turabi_Ecommerce.Application.Features.Account.Profile.Queries;
using Turabi_Ecommerce.Application.Features.Account.RefreshToken.Commands;
using Turabi_Ecommerce.Application.Features.Account.Register.Commands;
using Turabi_Ecommerce.Application.Features.Account.Search.Queries;
using Turabi_Ecommerce.Application.Features.Account.SetCustomerActive.Commands;

namespace Turabi_Ecommerce.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AccountController : ControllerBase
{

    private readonly IMediator _mediator;

    public AccountController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("admin/accounts")]
    public async Task<IActionResult> SearchAccounts(
        [FromQuery, StringLength(200)] string? searchTerm = null,
        [FromQuery, Range(1, 1000000)] int pageNumber = 1,
        [FromQuery, Range(1, 50)] int pageSize = 10,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _mediator.Send(new SearchAccountsQuery(searchTerm, pageNumber, pageSize, isActive), cancellationToken));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("admin/accounts/status")]
    public async Task<IActionResult> SetCustomerStatus([FromBody] SetCustomerActiveCommand command,
        CancellationToken cancellationToken)
    {
        var updated = await _mediator.Send(command, cancellationToken);
        return updated ? NoContent() : NotFound(new { message = "Customer account not found." });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterCommand command, CancellationToken cancellationToken)
    {

        var result = await _mediator.Send(command, cancellationToken);

        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            command,
            cancellationToken);

        return result.Success
            ? Ok(result)
            : BadRequest(result);
    }

    [Authorize]
    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile(
    CancellationToken cancellationToken)
    {
        var query = new GetProfileQuery();

        var result = await _mediator.Send(
            query,
            cancellationToken);

        return result.Success
            ? Ok(result)
            : NotFound(result);
    }
    [AllowAnonymous]
    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken(
    [FromBody] RefreshTokenCommand command,
    CancellationToken cancellationToken)
    {
        try
        {
            var result = await _mediator.Send(command, cancellationToken);
            return result.Success ? Ok(result) : Unauthorized(result);
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            return StatusCode(StatusCodes.Status499ClientClosedRequest);
        }
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
    [FromBody] LogoutCommand command,
    CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            command,
            cancellationToken);

        return result.Success
            ? Ok(result)
            : BadRequest(result);
    }
}
