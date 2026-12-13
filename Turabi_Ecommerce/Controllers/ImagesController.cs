using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Images.Change.Commands;
using Turabi_Ecommerce.Application.Features.Images.Get.Queries;

namespace Turabi_Ecommerce.Controllers;

[ApiController]
[Authorize]
public sealed class ImagesController : ControllerBase
{
    private readonly IMediator _mediator;

    public ImagesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Authorize(Roles = "Customer")]
    [HttpGet("api/catalog/{id:int}/images")]
    public Task<IActionResult> CatalogGallery(int id, CancellationToken ct)
        => Run(new GetProductImages(id, StorefrontOnly: true), ct);

    [Authorize(Roles = "Admin")]
    [HttpGet("api/products/{id:int}/images")]
    public async Task<IActionResult> Products(int id, CancellationToken ct)
        => await Run(new GetProductImages(id), ct);

    [Authorize(Roles = "Admin")]
    [HttpPost("api/products/{id:int}/images")]
    [RequestSizeLimit(43_000_000)]
    public async Task<IActionResult> UploadProducts(int id, [FromForm] List<IFormFile> files, CancellationToken ct)
    {
        var uploads = files.Select(Open).ToArray();
        try { return await Run(new ChangeProductImages(id, ImageChange.Add, Files: uploads), ct); }
        finally { foreach (var image in uploads) await image.Content.DisposeAsync(); }
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("api/products/{id:int}/images/{imageId:int}/replace")]
    [RequestSizeLimit(5_300_000)]
    public async Task<IActionResult> ReplaceProduct(int id, int imageId, IFormFile file, CancellationToken ct)
    {
        var upload = Open(file);
        await using var stream = upload.Content;
        return await Run(new ChangeProductImages(id, ImageChange.Replace, imageId, [upload]), ct);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("api/products/{id:int}/images/{imageId:int}/delete")]
    public Task<IActionResult> RemoveProduct(int id, int imageId, CancellationToken ct)
        => Run(new ChangeProductImages(id, ImageChange.Remove, imageId), ct);

    [Authorize(Roles = "Admin")]
    [HttpPost("api/products/{id:int}/images/{imageId:int}/primary")]
    public Task<IActionResult> PrimaryProduct(int id, int imageId, CancellationToken ct)
        => Run(new ChangeProductImages(id, ImageChange.Primary, imageId), ct);

    [Authorize(Roles = "Admin")]
    [HttpPost("api/products/{id:int}/images/reorder")]
    public Task<IActionResult> ReorderProducts(int id, [FromBody] int[] orderedIds, CancellationToken ct)
        => Run(new ChangeProductImages(id, ImageChange.Reorder, OrderedIds: orderedIds), ct);

    [Authorize(Roles = "Admin")]
    [HttpPost("api/categories/{id:int}/image")]
    [RequestSizeLimit(5_300_000)]
    public async Task<IActionResult> UploadCategory(int id, IFormFile file, CancellationToken ct)
    {
        var upload = Open(file);
        await using var stream = upload.Content;
        return await Run(new ChangeCategoryImage(id, upload), ct);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("api/categories/{id:int}/image/delete")]
    public Task<IActionResult> RemoveCategory(int id, CancellationToken ct)
        => Run(new ChangeCategoryImage(id, null), ct);

    [HttpPost("api/account/profile/image")]
    [RequestSizeLimit(5_300_000)]
    public async Task<IActionResult> UploadProfile(IFormFile file, CancellationToken ct)
    {
        var upload = Open(file);
        await using var stream = upload.Content;
        return await Run(new ChangeProfileImage(upload), ct);
    }

    [HttpGet("api/account/profile/image")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Profile(CancellationToken ct)
    {
        var image = await _mediator.Send(new GetProfileImage(), ct);
        if (image is null) return NotFound();
        var contentType = image.Extension switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        };
        return File(image.Content, contentType);
    }

    [HttpPost("api/account/profile/image/delete")]
    public Task<IActionResult> RemoveProfile(CancellationToken ct) => Run(new ChangeProfileImage(null), ct);

    private static ImageUpload Open(IFormFile file) => new(file.FileName, file.Length, file.OpenReadStream());

    private async Task<IActionResult> Run<T>(IRequest<DetailsResponseModel<T>> request, CancellationToken ct)
    {
        try
        {
            var response = await _mediator.Send(request, ct);
            return response.Success ? Ok(response) : BadRequest(response);
        }
        catch (InvalidImageException ex) { return BadRequest(new { message = ex.Message }); }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            return StatusCode(StatusCodes.Status499ClientClosedRequest);
        }
    }
}
