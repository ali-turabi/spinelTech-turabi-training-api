namespace Turabi_Ecommerce.Application.Common.Models;

public record ImageUpload(string FileName, long Length, Stream Content);
