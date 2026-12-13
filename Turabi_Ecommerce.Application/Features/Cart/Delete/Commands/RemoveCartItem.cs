using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;

namespace Turabi_Ecommerce.Application.Features.Cart.Delete.Commands;

public sealed record RemoveCartItem(int Id) : IRequest<AbstractViewModel>;
