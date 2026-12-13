using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Common.Interfaces;

public interface ISystemLookupService
{
    Task<SystemLookup> GetRequiredActiveLookupAsync(
        string type,
        string code,
        CancellationToken cancellationToken = default);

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
    Task<TemplateResult> RenderTemplateAsync(
        string type,
        string code,
        IReadOnlyDictionary<string, string> values,
        CancellationToken cancellationToken = default);
}
