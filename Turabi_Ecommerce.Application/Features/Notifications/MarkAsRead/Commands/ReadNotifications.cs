using MediatR;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Notifications.Dtos;

namespace Turabi_Ecommerce.Application.Features.Notifications.MarkAsRead.Commands;

public sealed record ReadNotifications : IRequest<DetailsResponseModel<NotificationReadState>>;
