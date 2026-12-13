using Turabi_Ecommerce.Application.Common.Constants;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Common.Services;

public class SystemLookupService : ISystemLookupService
{
    private static readonly IReadOnlyDictionary<string, int> OrderStatusValues =
        new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            [SystemLookupKeys.Pending] = 0,
            [SystemLookupKeys.Confirmed] = 1,
            [SystemLookupKeys.Shipped] = 2,
            [SystemLookupKeys.Delivered] = 3,
            [SystemLookupKeys.Cancelled] = 4
        };

    private static readonly IReadOnlyDictionary<int, string> OrderStatusCodes =
        OrderStatusValues.ToDictionary(x => x.Value, x => x.Key);

    private readonly IApplicationDbContext _context;

    public SystemLookupService(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<SystemLookup> GetRequiredActiveLookupAsync(
        string type,
        string code,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(type) ||
            string.IsNullOrWhiteSpace(code))
        {
            throw new InvalidOperationException(
                "A required system lookup type and code must be provided.");
        }

        var lookup = await _context.SystemLookups
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Type == type && x.Code == code,
                cancellationToken);

        if (lookup is null)
        {
            throw new InvalidOperationException(
                $"Required system lookup '{type}/{code}' was not found.");
        }

        if (!lookup.IsActive)
        {
            throw new InvalidOperationException(
                $"Required system lookup '{type}/{code}' is inactive.");
        }

        return lookup;
    }

    public async Task<int> GetRequiredNumericValueAsync(
        string type,
        string code,
        CancellationToken cancellationToken = default)
    {
        var lookup = await GetRequiredActiveLookupAsync(
            type, code, cancellationToken);

        if (!lookup.NumericValue.HasValue)
        {
            throw new InvalidOperationException(
                $"Required system lookup '{type}/{code}' has no numeric value.");
        }

        return lookup.NumericValue.Value;
    }

    public async Task<int> GetRequiredOrderStatusNumericValueAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = code?.Trim().ToUpperInvariant();

        if (normalizedCode is null ||
            !OrderStatusValues.TryGetValue(normalizedCode, out var expectedValue))
        {
            throw new InvalidOperationException(
                $"'{code}' is not a supported order status code.");
        }

        var numericValue = await GetRequiredNumericValueAsync(
            SystemLookupKeys.OrderStatusType,
            normalizedCode,
            cancellationToken);

        if (numericValue != expectedValue)
        {
            throw new InvalidOperationException(
                $"System lookup '{SystemLookupKeys.OrderStatusType}/{normalizedCode}' " +
                $"must have numeric value {expectedValue}.");
        }

        return numericValue;
    }

    public async Task<SystemLookup?> FindActiveOrderStatusByNumericValueAsync(
        int numericValue,
        CancellationToken cancellationToken = default)
    {
        if (!OrderStatusCodes.TryGetValue(numericValue, out var code))
        {
            return null;
        }

        var lookup = await GetRequiredActiveLookupAsync(
            SystemLookupKeys.OrderStatusType,
            code,
            cancellationToken);

        if (lookup.NumericValue != numericValue)
        {
            throw new InvalidOperationException(
                $"System lookup '{SystemLookupKeys.OrderStatusType}/{code}' " +
                $"must have numeric value {numericValue}.");
        }

        if (string.IsNullOrWhiteSpace(lookup.Name))
        {
            throw new InvalidOperationException(
                $"Required system lookup " +
                $"'{SystemLookupKeys.OrderStatusType}/{code}' has no display name.");
        }

        return lookup;
    }

    public async Task<IReadOnlyDictionary<int, string>>
        GetRequiredOrderStatusNamesAsync(
            IEnumerable<int> numericValues,
            CancellationToken cancellationToken = default)
    {
        var values = numericValues.Distinct().ToArray();
        if (values.Length == 0)
        {
            return new Dictionary<int, string>();
        }

        var expectedCodes = values.ToDictionary(
            value => value,
            value => OrderStatusCodes.TryGetValue(value, out var code)
                ? code
                : throw new InvalidOperationException(
                    $"Order status numeric value '{value}' is not supported."));
        var requestedCodes = expectedCodes.Values.ToArray();

        var lookups = await _context.SystemLookups
            .AsNoTracking()
            .Where(x =>
                x.Type == SystemLookupKeys.OrderStatusType &&
                requestedCodes.Contains(x.Code))
            .Select(x => new
            {
                x.Code,
                x.Name,
                x.NumericValue,
                x.IsActive
            })
            .ToListAsync(cancellationToken);

        var names = new Dictionary<int, string>();

        foreach (var value in values)
        {
            var expectedCode = expectedCodes[value];
            var matches = lookups
                .Where(x => string.Equals(
                    x.Code, expectedCode, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (matches.Count != 1 ||
                matches[0].NumericValue != value)
            {
                throw new InvalidOperationException(
                    $"Required active system lookup " +
                    $"'{SystemLookupKeys.OrderStatusType}/{expectedCode}' " +
                    "is missing or ambiguous.");
            }

            if (!matches[0].IsActive)
            {
                throw new InvalidOperationException(
                    $"Required system lookup " +
                    $"'{SystemLookupKeys.OrderStatusType}/{expectedCode}' is inactive.");
            }

            if (string.IsNullOrWhiteSpace(matches[0].Name))
            {
                throw new InvalidOperationException(
                    $"Required system lookup " +
                    $"'{SystemLookupKeys.OrderStatusType}/{expectedCode}' " +
                    "has no display name.");
            }

            names.Add(value, matches[0].Name);
        }

        return names;
    }

    public async Task<string> GetRequiredRoleNameAsync(
        string roleCode,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = roleCode?.Trim().ToUpperInvariant();
        var (expectedCode, expectedValue, expectedName) = normalizedCode switch
        {
            SystemLookupKeys.Customer =>
                (SystemLookupKeys.Customer, 1, "Customer"),
            SystemLookupKeys.Admin =>
                (SystemLookupKeys.Admin, 2, "Admin"),
            _ => throw new InvalidOperationException(
                $"User role '{roleCode}' is invalid.")
        };

        var lookup = await GetRequiredActiveLookupAsync(
            SystemLookupKeys.UserRoleType,
            expectedCode,
            cancellationToken);

        if (lookup.NumericValue != expectedValue || string.IsNullOrWhiteSpace(lookup.Name))
        {
            throw new InvalidOperationException(
                $"System lookup '{SystemLookupKeys.UserRoleType}/{expectedCode}' " +
                "has invalid role values.");
        }

        return expectedName;
    }


    public async Task<TemplateResult> RenderTemplateAsync(
        string type,
        string code,
        IReadOnlyDictionary<string, string> values,
        CancellationToken cancellationToken = default)
    {
        if (type != "EMAIL_TEMPLATE" &&
            type != "NOTIFICATION_TEMPLATE")
        {
            throw new InvalidOperationException(
                "Invalid template type.");
        }

        if (values is null)
        {
            throw new ArgumentNullException(nameof(values));
        }

        var lookup = await GetRequiredActiveLookupAsync(
            type,
            code,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(lookup.Subject) ||
            string.IsNullOrWhiteSpace(lookup.Body))
        {
            throw new InvalidOperationException(
                $"Template '{type}/{code}' has no subject or body.");
        }

        string subject = lookup.Subject;
        string body = lookup.Body;

        foreach (var item in values)
        {
            string placeholder = "{" + item.Key + "}";

            subject = subject.Replace(
                placeholder,
                item.Value,
                StringComparison.Ordinal);

            body = body.Replace(
                placeholder,
                item.Value,
                StringComparison.Ordinal);
        }

        return new TemplateResult
        {
            SystemLookupId = lookup.Id,
            Subject = subject,
            Body = body
        };
    }


}
