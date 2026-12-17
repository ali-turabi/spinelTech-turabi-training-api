using Turabi_Ecommerce.Application.Common.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Account.Register.Commands;
using Turabi_Ecommerce.Application.Common.Services;
using Turabi_Ecommerce.Domain.Entities;
namespace Turabi_Ecommerce.Application.Features.Account.Register.Handlers;

public class RegisterCommandHandler : IRequestHandler<RegisterCommand, AbstractViewModel>
{
    private readonly IApplicationDbContext _context;
    private readonly ISystemLookupService _systemLookupService;

    public RegisterCommandHandler(
        IApplicationDbContext context,
        ISystemLookupService systemLookupService)
    {
        _context = context;
        _systemLookupService = systemLookupService;
    }
    public async Task<AbstractViewModel> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.FullName) || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return new() { Success = false, NotificationCode = "UI_REGISTER_REQUIRED", Message = "All fields are required." };
        var email = request.Email.Trim();
        if (await _context.Users.AnyAsync(x => x.Email == email, cancellationToken))
            return new() { Success = false, NotificationCode = "UI_EMAIL_TAKEN", Message = "Email already exists." };

        await _systemLookupService.GetRequiredRoleNameAsync(
            SystemLookupKeys.Customer, cancellationToken);

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = SystemLookupKeys.Customer,
            CreatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync(cancellationToken);
        return new() { Success = true, EntityId = user.Id, Message = "User registered successfully." };
    }
}
