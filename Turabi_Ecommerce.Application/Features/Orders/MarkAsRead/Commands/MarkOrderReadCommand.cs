using MediatR;

namespace Turabi_Ecommerce.Application.Features.Orders.MarkAsRead.Commands;

public sealed record MarkOrderReadCommand(int Id) : IRequest<bool>;
