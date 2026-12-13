using Turabi_Ecommerce.Application.Features.Images.Dtos;
using MediatR;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;

namespace Turabi_Ecommerce.Application.Features.Images.Get.Queries;

public record GetProductImages(int ProductId, bool StorefrontOnly = false) : IRequest<DetailsResponseModel<IReadOnlyList<ProductImageDto>>>;
