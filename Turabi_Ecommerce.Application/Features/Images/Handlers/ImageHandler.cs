using Turabi_Ecommerce.Application.Features.Images.Change.Commands;
using Turabi_Ecommerce.Application.Features.Images.Dtos;
using Turabi_Ecommerce.Application.Features.Images.Get.Queries;
using System.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Features.Images.Handlers;

public sealed class ImageHandler(IApplicationDbContext db, IFileStorageService storage, ICurrentUserService user)
    : IRequestHandler<GetProductImages, DetailsResponseModel<IReadOnlyList<ProductImageDto>>>,
      IRequestHandler<ChangeProductImages, DetailsResponseModel<IReadOnlyList<ProductImageDto>>>,
      IRequestHandler<ChangeCategoryImage, DetailsResponseModel<string>>,
      IRequestHandler<ChangeProfileImage, DetailsResponseModel<string>>,
      IRequestHandler<GetProfileImage, StoredProfileImage?>
{
    private IQueryable<ProductImage> ActiveImages(int productId) => db.ProductImages
        .Where(i => i.ProductId == productId && !i.IsDeleted)
        .OrderBy(i => i.DisplayOrder).ThenBy(i => i.Id);

    private static IReadOnlyList<ProductImageDto> Map(IEnumerable<ProductImage> images) =>
        images.OrderBy(i => i.DisplayOrder).ThenBy(i => i.Id)
            .Select(i => new ProductImageDto(i.Id, i.ImagePath, i.IsPrimary, i.DisplayOrder)).ToList();

    public async Task<DetailsResponseModel<IReadOnlyList<ProductImageDto>>> Handle(GetProductImages request, CancellationToken ct)
    {
        if (!await db.Products.AnyAsync(p => p.Id == request.ProductId && !p.IsDeleted &&
            (!request.StorefrontOnly || !p.Category.IsDeleted), ct))
            return Failure<IReadOnlyList<ProductImageDto>>("Product not found.");

        var images = await ActiveImages(request.ProductId).AsNoTracking().ToListAsync(ct);
        return Success(Map(images));
    }

    public async Task<DetailsResponseModel<IReadOnlyList<ProductImageDto>>> Handle(ChangeProductImages request, CancellationToken ct)
    {
        var files = request.Files ?? [];
        var addedPaths = new List<string>();
        string? replacedPath = null;
        var committed = false;
        try
        {
            if (request.Change == ImageChange.Add && (files.Count == 0 || files.Count > 8))
                throw new InvalidImageException("Select between one and eight images.");
            if (request.Change == ImageChange.Add && files.Count > storage.MaxProductImages)
                return Failure<IReadOnlyList<ProductImageDto>>($"Select up to {storage.MaxProductImages} images.");
            if (request.Change == ImageChange.Replace && files.Count != 1)
                return Failure<IReadOnlyList<ProductImageDto>>("Select one replacement image.");

            foreach (var file in files)
                addedPaths.Add(await storage.UploadAsync(ImageFolder.Products, file, ct));

            await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            if (!await db.TryAcquireImageLockAsync(ImageFolder.Products, request.ProductId, ct))
                return Failure<IReadOnlyList<ProductImageDto>>("The images are being updated. Try again.");
            if (!await db.Products.AnyAsync(p => p.Id == request.ProductId && !p.IsDeleted, ct))
                return Failure<IReadOnlyList<ProductImageDto>>("Product not found.");

            var images = await ActiveImages(request.ProductId).ToListAsync(ct);
            var selected = images.Find(i => i.Id == request.ImageId);
            if (request.Change is ImageChange.Replace or ImageChange.Remove or ImageChange.Primary && selected is null)
                return Failure<IReadOnlyList<ProductImageDto>>("Image not found.");

            switch (request.Change)
            {
                case ImageChange.Add:
                    if (images.Count + addedPaths.Count > storage.MaxProductImages)
                        return Failure<IReadOnlyList<ProductImageDto>>($"A product can have up to {storage.MaxProductImages} images.");
                    var order = images.Count == 0 ? 0 : images.Max(i => i.DisplayOrder) + 1;
                    foreach (var path in addedPaths)
                    {
                        var image = new ProductImage
                        {
                            ProductId = request.ProductId,
                            ImagePath = path,
                            IsPrimary = images.Count == 0,
                            DisplayOrder = order++
                        };
                        db.ProductImages.Add(image);
                        images.Add(image);
                    }
                    break;
                case ImageChange.Replace:
                    replacedPath = selected!.ImagePath;
                    selected.ImagePath = addedPaths[0];
                    break;
                case ImageChange.Remove:
                    replacedPath = selected!.ImagePath;
                    selected.IsDeleted = true;
                    images.Remove(selected);
                    if (selected.IsPrimary && images.Count > 0)
                    {
                        selected.IsPrimary = false;
                        await db.SaveChangesAsync(ct);
                        images[0].IsPrimary = true;
                    }
                    break;
                case ImageChange.Primary:
                    if (!selected!.IsPrimary)
                    {
                        var current = images.Find(i => i.IsPrimary);
                        if (current is not null)
                        {
                            current.IsPrimary = false;
                            await db.SaveChangesAsync(ct);
                        }
                        selected.IsPrimary = true;
                    }
                    break;
                case ImageChange.Reorder:
                    var ids = request.OrderedIds ?? [];
                    if (ids.Count != images.Count || ids.Distinct().Count() != images.Count ||
                        images.Any(i => !ids.Contains(i.Id)))
                        return Failure<IReadOnlyList<ProductImageDto>>("Send each active image exactly once.");
                    var byId = images.ToDictionary(i => i.Id);
                    for (var index = 0; index < ids.Count; index++)
                        byId[ids[index]].DisplayOrder = index;
                    break;
                default:
                    return Failure<IReadOnlyList<ProductImageDto>>("Unsupported image operation.");
            }

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(CancellationToken.None);
            committed = true;
            if (replacedPath is not null)
                await storage.DeleteAsync(ImageFolder.Products, replacedPath, CancellationToken.None);

            return Success(Map(images));
        }
        finally
        {
            if (!committed)
                foreach (var path in addedPaths)
                    await storage.DeleteAsync(ImageFolder.Products, path, CancellationToken.None);
        }
    }

    public Task<DetailsResponseModel<string>> Handle(ChangeCategoryImage request, CancellationToken ct) =>
        ChangeSingle(ImageFolder.Categories, request.CategoryId, request.File, async () =>
        {
            var category = await db.Categories.SingleOrDefaultAsync(c => c.Id == request.CategoryId && !c.IsDeleted, ct);
            return category is null ? null : (category.ImagePath, (Action<string?>)(path => category.ImagePath = path));
        }, ct);

    public Task<DetailsResponseModel<string>> Handle(ChangeProfileImage request, CancellationToken ct) =>
        ChangeSingle(ImageFolder.Users, user.UserId ?? 0, request.File, async () =>
        {
            var account = await db.Users.SingleOrDefaultAsync(u => u.Id == user.UserId && !u.IsDeleted, ct);
            return account is null ? null : (account.ProfileImagePath, (Action<string?>)(path => account.ProfileImagePath = path));
        }, ct);

    public async Task<StoredProfileImage?> Handle(GetProfileImage request, CancellationToken ct)
    {
        var path = await db.Users.AsNoTracking().Where(u => u.Id == user.UserId && !u.IsDeleted)
            .Select(u => u.ProfileImagePath).SingleOrDefaultAsync(ct);
        if (path is null) return null;
        var stream = await storage.OpenAsync(ImageFolder.Users, path, ct);
        return stream is null ? null : new StoredProfileImage(stream, Path.GetExtension(path));
    }

    private async Task<DetailsResponseModel<string>> ChangeSingle(ImageFolder folder, int ownerId, ImageUpload? file,
        Func<Task<(string? Current, Action<string?> Set)?>> load, CancellationToken ct)
    {
        var path = file is null ? null : await storage.UploadAsync(folder, file, ct);
        var committed = false;
        try
        {
            await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            if (!await db.TryAcquireImageLockAsync(folder, ownerId, ct))
                return Failure<string>("The image is being updated. Try again.");
            var target = await load();
            if (target is not { } item) return Failure<string>("The image owner was not found.");
            item.Set(path);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(CancellationToken.None);
            committed = true;
            if (item.Current is not null)
                await storage.DeleteAsync(folder, item.Current, CancellationToken.None);
            return new() { Success = true, Data = folder == ImageFolder.Users ? null : path };
        }
        finally
        {
            if (!committed && path is not null)
                await storage.DeleteAsync(folder, path, CancellationToken.None);
        }
    }

    private static DetailsResponseModel<T> Success<T>(T data) => new() { Success = true, Data = data };
    private static DetailsResponseModel<T> Failure<T>(string message) => new() { Success = false, Message = message };
}
