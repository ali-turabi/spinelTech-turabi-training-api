using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Common.Interfaces;

public interface ISystemLookupService
{
    Task<int> GetRequiredNumericValueAsync(
        string type,
        string code,
        CancellationToken cancellationToken = default);

    Task<int> GetRequiredOrderStatusNumericValueAsync(
        string code,
        CancellationToken cancellationToken = default);

    Task<SystemLookup?> FindActiveOrderStatusByNumericValueAsync(
        int numericValue,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<int, string>> GetRequiredOrderStatusNamesAsync(
        IEnumerable<int> numericValues,
        CancellationToken cancellationToken = default);

    Task<string> GetRequiredRoleNameAsync(
        string roleCode,
        CancellationToken cancellationToken = default);
}
