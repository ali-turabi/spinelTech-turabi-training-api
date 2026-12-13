namespace Turabi_Ecommerce.Application.Features.SystemLookups.Get.Queries;

public class SystemLookupDto
{
    public int Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int? NumericValue { get; set; }
    public string? Subject { get; set; }
    public string? Body { get; set; }
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }
}
