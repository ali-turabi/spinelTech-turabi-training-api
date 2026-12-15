using Turabi_Ecommerce.Application.Features.Images.Dtos;
using MediatR;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Images.Change.Dtos;

namespace Turabi_Ecommerce.Application.Features.Images.Change.Commands;

public record ChangeProductImages(int ProductId, ImageChange Change, int? ImageId = null,
    IReadOnlyList<ImageUpload>? Files = null, IReadOnlyList<int>? OrderedIds = null)
    : IRequest<DetailsResponseModel<IReadOnlyList<ProductImageDto>>>;
