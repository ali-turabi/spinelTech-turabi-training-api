using Turabi_Ecommerce.Application.Common.Models;
namespace Turabi_Ecommerce.Application.Common.Interfaces;

public interface IFileStorageService
{
    int MaxProductImages { get; }
    Task<string> UploadAsync(ImageFolder folder, ImageUpload image, CancellationToken cancellationToken);
    Task DeleteAsync(ImageFolder folder, string path, CancellationToken cancellationToken);
    Task<Stream?> OpenAsync(ImageFolder folder, string path, CancellationToken cancellationToken);
}
