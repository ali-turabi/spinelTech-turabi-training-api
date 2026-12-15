using MediatR;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Account.Profile.Dtos;

namespace Turabi_Ecommerce.Application.Features.Account.Profile.Queries;
// Current user's identity is resolved by the handler; no user-supplied ID.
public sealed record GetProfileQuery() : IRequest<DetailsResponseModel<UserProfileDto>>;
