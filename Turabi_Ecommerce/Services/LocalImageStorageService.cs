using Turabi_Ecommerce.Application.Common.Models;
using SkiaSharp;
using Turabi_Ecommerce.Application.Common.Interfaces;

namespace Turabi_Ecommerce.Services;

public sealed class LocalImageStorageService(IWebHostEnvironment environment, IConfiguration config,
    ILogger<LocalImageStorageService> logger) : IFileStorageService
{
    private static readonly SemaphoreSlim DecodeSlots = new(2);
    private readonly string root = ImageRoot(environment, config);
    private readonly long maxBytes = Math.Clamp(config.GetValue("Images:MaxBytes", 5242880L), 1024, 5242880);
    private readonly int maxDimension = Math.Clamp(config.GetValue("Images:MaxDimension", 4096), 128, 4096);
    private readonly string[] formats = config.GetSection("Images:AllowedFormats").Get<string[]>() ?? ["jpeg", "png", "webp"];
    public int MaxProductImages { get; } = Math.Clamp(config.GetValue("Images:MaxProductImages", 8), 1, 8);

    internal static string ImageRoot(IWebHostEnvironment environment, IConfiguration config)
    {
        var segment = config.GetValue("Images:StorageDirectory", "uploads");
        if (string.IsNullOrWhiteSpace(segment) || segment.Length > 40 ||
            segment.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not '-' and not '_'))
            throw new InvalidOperationException("Images:StorageDirectory must be a safe child directory name.");
        var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        return Path.Combine(webRoot, segment);
    }

    private static string Segment(ImageFolder folder) => folder switch
    {
        ImageFolder.Products => "products",
        ImageFolder.Categories => "categories",
        ImageFolder.Users => "users",
        ImageFolder.Banners => "banners",
        _ => throw new ArgumentOutOfRangeException(nameof(folder))
    };

    public async Task<string> UploadAsync(ImageFolder folder, ImageUpload image, CancellationToken ct)
    {
        if (image.Length <= 0 || image.Length > maxBytes)
            throw new InvalidImageException($"Select a non-empty image up to {maxBytes / 1048576d:0.##} MB.");

        var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
        var expected = extension switch
        {
            ".jpg" or ".jpeg" or ".jfif" => SKEncodedImageFormat.Jpeg,
            ".png" => SKEncodedImageFormat.Png,
            ".webp" => SKEncodedImageFormat.Webp,
            _ => throw new InvalidImageException("Only JPEG (including JFIF), PNG, and WebP images are supported.")
        };
        if (!formats.Contains(expected.ToString(), StringComparer.OrdinalIgnoreCase))
            throw new InvalidImageException("This image format is disabled.");

        await DecodeSlots.WaitAsync(ct);
        try
        {
            using var input = new MemoryStream((int)image.Length);
            var buffer = new byte[81920];
            int count;
            while ((count = await image.Content.ReadAsync(buffer, ct)) > 0)
            {
                if (input.Length + count > maxBytes)
                    throw new InvalidImageException("The image is larger than allowed.");
                input.Write(buffer, 0, count);
            }

            using var data = SKData.CreateCopy(input.GetBuffer().AsSpan(0, (int)input.Length).ToArray());
            using var codec = SKCodec.Create(data);
            if (codec is null || codec.EncodedFormat != expected || codec.FrameCount > 1)
                throw new InvalidImageException("The file is invalid, animated, or does not match its extension.");

            var dimensions = codec.Info;
            if (dimensions.Width <= 0 || dimensions.Height <= 0 ||
                dimensions.Width > maxDimension || dimensions.Height > maxDimension ||
                (long)dimensions.Width * dimensions.Height > 16_777_216)
                throw new InvalidImageException($"Image dimensions cannot exceed {maxDimension} pixels per side.");

            var info = new SKImageInfo(dimensions.Width, dimensions.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
            using var bitmap = new SKBitmap(info);
            if (codec.GetPixels(info, bitmap.GetPixels()) != SKCodecResult.Success)
                throw new InvalidImageException("The image could not be fully decoded.");

            var segment = Segment(folder);
            var file = $"{Guid.NewGuid():N}{extension}";
            var directory = Path.Combine(root, segment);
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, file);
            try
            {
                await using var target = new FileStream(path + ".tmp", FileMode.CreateNew, FileAccess.Write,
                    FileShare.None, 81920, FileOptions.Asynchronous);
                input.Position = 0;
                await input.CopyToAsync(target, ct);
                await target.DisposeAsync();
                File.Move(path + ".tmp", path);
            }
            finally
            {
                TryDelete(path + ".tmp");
            }
            return $"/uploads/{segment}/{file}";
        }
        finally
        {
            DecodeSlots.Release();
        }
    }

    public Task DeleteAsync(ImageFolder folder, string path, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        TryDelete(Resolve(folder, path));
        return Task.CompletedTask;
    }

    public Task<Stream?> OpenAsync(ImageFolder folder, string path, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        try
        {
            return Task.FromResult<Stream?>(new FileStream(Resolve(folder, path), FileMode.Open,
                FileAccess.Read, FileShare.Read | FileShare.Delete, 81920, FileOptions.Asynchronous));
        }
        catch (FileNotFoundException) { return Task.FromResult<Stream?>(null); }
        catch (DirectoryNotFoundException) { return Task.FromResult<Stream?>(null); }
    }

    private string Resolve(ImageFolder folder, string path)
    {
        var segment = Segment(folder);
        var prefix = $"/uploads/{segment}/";
        if (!path.StartsWith(prefix, StringComparison.Ordinal))
            throw new InvalidOperationException("Invalid stored image path.");
        var name = path[prefix.Length..];
        if (!IsStoredImageName(name))
            throw new InvalidOperationException("Invalid stored image filename.");
        return Path.Combine(root, segment, name);
    }

    internal static bool IsStoredImageName(string name) =>
        name.Length > 32 && Guid.TryParseExact(name[..32], "N", out _) &&
        name[32..] is ".jpg" or ".jpeg" or ".jfif" or ".png" or ".webp";

    private void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not clean up image {FileName}", Path.GetFileName(path));
        }
    }
}
