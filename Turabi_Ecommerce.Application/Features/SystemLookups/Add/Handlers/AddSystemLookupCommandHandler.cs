using Turabi_Ecommerce.Application.Common.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.SystemLookups.Add.Commands;
namespace Turabi_Ecommerce.Application.Features.SystemLookups.Add.Handlers;

public class AddSystemLookupCommandHandler : IRequestHandler<AddSystemLookupCommand, AbstractViewModel>
{
    private readonly IApplicationDbContext _context;
    private readonly NotificationTemplateCache _cache;
    public AddSystemLookupCommandHandler(IApplicationDbContext context, NotificationTemplateCache cache)
        => (_context, _cache) = (context, cache);
    public async Task<AbstractViewModel> Handle(AddSystemLookupCommand request, CancellationToken ct)
    {
        string type = request.Type?.Trim().ToUpperInvariant() ?? "";
        string code = request.Code?.Trim().ToUpperInvariant() ?? "";
        string name = request.Name?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
            return new() { Success = false, Message = "Code and Name are required." };
        var lookup = await _context.SystemLookups.FirstOrDefaultAsync(x => x.Id == request.Id && !x.IsDeleted, ct);
        if (lookup is null) return new() { Success = false, Message = "Lookup not found." };

        if (lookup.Type == NotificationTemplates.Type || type == NotificationTemplates.Type)
        {
            if (type != lookup.Type || code != lookup.Code || !request.IsActive ||
                !NotificationTemplates.Valid(code, request.Subject, request.Body))
                return new() { Success = false, Message = "Keep the original notification code and placeholders and supply an active plain-text title and message." };
        }
        else if (lookup.Type is "ORDER_STATUS" or "USER_ROLE")
        {
            if (type != lookup.Type || code != lookup.Code ||
                request.NumericValue != lookup.NumericValue || request.IsActive != lookup.IsActive)
                return new() { Success = false, Message = "System lookups require their original type, code, numeric value, and active state." };
        }
        else if (type != lookup.Type && type is not ("LOOKUP" or "EMAIL_TEMPLATE" or "NOTIFICATION_TEMPLATE"))
        {
            return new() { Success = false, Message = "Choose a supported lookup type." };
        }

        if (await _context.SystemLookups.AnyAsync(x => !x.IsDeleted && x.Type == type && x.Code == code && x.Id != request.Id, ct))
            return new() { Success = false, Message = "Type and Code must be unique." };

        if (type == "ORDER_STATUS" && await _context.SystemLookups.AnyAsync(x => !x.IsDeleted &&
            x.Type == type && x.Id != request.Id && x.Name.ToUpper() == name.ToUpperInvariant(), ct))
            return new() { Success = false, Message = "Order status names must be unique." };

        lookup.Type = type;
        lookup.Code = code;
        lookup.Name = name;
        lookup.NumericValue = request.NumericValue;
        lookup.Subject = request.Subject;
        lookup.Body = request.Body;
        lookup.IsActive = request.IsActive;
        lookup.SortOrder = request.SortOrder;
        lookup.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(ct);
        if (type == NotificationTemplates.Type) _cache.Invalidate();
        return new() { EntityId = lookup.Id, Success = true, Message = "Lookup updated successfully." };
    }
}
