using MediatR;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Common.Pagination;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Features.Notifications.GetUnreadCount.Queries;

public sealed record GetUnreadNotifications : IRequest<DetailsResponseModel<int>>;
