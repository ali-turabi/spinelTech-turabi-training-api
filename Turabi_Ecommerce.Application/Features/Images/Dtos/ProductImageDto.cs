using MediatR;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;

namespace Turabi_Ecommerce.Application.Features.Images.Dtos;

public record ProductImageDto(int Id, string ImagePath, bool IsPrimary, int DisplayOrder);
