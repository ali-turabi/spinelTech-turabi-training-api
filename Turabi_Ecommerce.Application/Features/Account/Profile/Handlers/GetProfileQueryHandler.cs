using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Account.Profile.Queries;
using Turabi_Ecommerce.Application.Features.Account.Profile.Dtos;

namespace Turabi_Ecommerce.Application.Features.Account.Profile.Handlers;

public sealed class GetProfileQueryHandler : IRequestHandler<GetProfileQuery, DetailsResponseModel<UserProfileDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly ISystemLookupService _systemLookupService;

    public GetProfileQueryHandler(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        ISystemLookupService systemLookupService)
    {
        _db = db;
        _currentUser = currentUser;
        _systemLookupService = systemLookupService;
    }
    public async Task<DetailsResponseModel<UserProfileDto>> Handle(GetProfileQuery request, CancellationToken cancellationToken)
    {
        var id = _currentUser.UserId;
        if (id is null) return new() { Success = false, Message = "Unauthorized." };
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id.Value && !x.IsDeleted, cancellationToken);
        if (user is null) return new() { Success = false, Message = "User not found." };

        var roleName = await _systemLookupService.GetRequiredRoleNameAsync(
            user.Role, cancellationToken);

        return new()
        {
            Success = true,
            Message = "Profile retrieved successfully.",
            Data = new UserProfileDto
            {
                Id = user.Id,
                FullName = user.FullName,
                HasProfileImage = user.ProfileImagePath is not null,
                ProfileImagePath = user.ProfileImagePath,
                Email = user.Email,
                Role = roleName
            }
        };
    }












}
