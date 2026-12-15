using MediatR;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;

namespace Turabi_Ecommerce.Application.Features.Images.Change.Dtos;

public enum ImageChange { Add, Replace, Remove, Primary, Reorder }
