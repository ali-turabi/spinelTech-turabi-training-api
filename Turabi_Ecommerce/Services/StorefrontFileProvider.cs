using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;

namespace Turabi_Ecommerce.Services;

public sealed class StorefrontFileProvider(IFileProvider inner, string storageDirectory) : IFileProvider
{
    private bool IsAllowed(string path)
    {
        var segments = path.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries);
        if (segments.Any(segment => segment is "." or ".." || segment.EndsWith('.') ||
            segment.EndsWith(' ') || (segment.Contains(':') || segment.Contains('~'))))
            return false;

        return segments.Length == 0 || (!segments[0].Equals(storageDirectory, StringComparison.OrdinalIgnoreCase) &&
            !segments[0].Equals("uploads", StringComparison.OrdinalIgnoreCase));
    }

    public IFileInfo GetFileInfo(string subpath) =>
        IsAllowed(subpath) ? inner.GetFileInfo(subpath) : new NotFoundFileInfo(subpath);

    public IDirectoryContents GetDirectoryContents(string subpath) =>
        IsAllowed(subpath) ? inner.GetDirectoryContents(subpath) : NotFoundDirectoryContents.Singleton;

    public IChangeToken Watch(string filter) => NullChangeToken.Singleton;
}
