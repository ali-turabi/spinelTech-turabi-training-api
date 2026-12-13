using MediatR;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;

namespace Turabi_Ecommerce.Application.Features.Images.Change.Commands;

public record ChangeCategoryImage(int CategoryId, ImageUpload? File) : IRequest<DetailsResponseModel<string>>;
