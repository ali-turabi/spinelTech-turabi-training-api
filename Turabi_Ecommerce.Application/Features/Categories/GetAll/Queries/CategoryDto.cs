namespace Turabi_Ecommerce.Application.Features.Categories.GetAll.Queries;

public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ImagePath { get; set; }
    public string? Description { get; set; }
}