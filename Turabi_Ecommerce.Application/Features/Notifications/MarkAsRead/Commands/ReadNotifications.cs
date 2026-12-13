using Turabi_Ecommerce.Application.Features.Notifications.Dtos;
using MediatR;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Common.Pagination;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Features.Notifications.MarkAsRead.Commands;

public sealed record ReadNotifications(int Id) : IRequest<DetailsResponseModel<NotificationReadState>>;
