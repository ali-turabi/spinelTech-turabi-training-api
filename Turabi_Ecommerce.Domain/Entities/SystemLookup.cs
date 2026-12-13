
using Turabi_Ecommerce.Domain.Common;

namespace Turabi_Ecommerce.Domain.Entities;

public class SystemLookup : BaseEntity
{
    public int Id { get; set; }

    public string Type { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int? NumericValue { get; set; }

    public string? Subject { get; set; }

    public string? Body { get; set; }

    public bool IsActive { get; set; } = true;

    public int SortOrder { get; set; }
}
