using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;

namespace Turabi_Ecommerce.Services;

public sealed class PublicImageFileProvider(IFileProvider inner, bool defaults) : IFileProvider
{
    public IFileInfo GetFileInfo(string subpath)
    {
        var name = subpath.TrimStart('/');
        var allowed = defaults
            ? name is "product.svg" or "category.svg" or "user.svg" or "banner.svg"
            : LocalImageStorageService.IsStoredImageName(name);
        return allowed ? inner.GetFileInfo(name) : new NotFoundFileInfo(subpath);
    }

    public IDirectoryContents GetDirectoryContents(string subpath) => NotFoundDirectoryContents.Singleton;
    public IChangeToken Watch(string filter) => NullChangeToken.Singleton;
}
