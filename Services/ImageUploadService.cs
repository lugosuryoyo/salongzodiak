using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Options;

namespace SalongZodiak.Services;

public class ImageUploadService(IOptions<ImageStorageOptions> options)
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".svg"
    };

    private readonly ImageStorageOptions _options = options.Value;

    public string RootPath => Path.IsPathRooted(_options.RootPath)
        ? _options.RootPath
        : Path.Combine(AppContext.BaseDirectory, _options.RootPath);

    public string PublicBasePath => _options.PublicBasePath.TrimEnd('/');

    public void EnsureDirectoryExists()
    {
        Directory.CreateDirectory(RootPath);
    }

    public async Task<string> SaveImageAsync(IBrowserFile file, CancellationToken cancellationToken = default)
    {
        var ext = Path.GetExtension(file.Name);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
        {
            throw new InvalidOperationException("Endast JPG, PNG, WebP eller SVG tillåts.");
        }

        if (file.Size > _options.MaxUploadBytes)
        {
            throw new InvalidOperationException($"Bilden får vara max {_options.MaxUploadBytes / (1024 * 1024)} MB.");
        }

        EnsureDirectoryExists();

        var fileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        var fullPath = Path.Combine(RootPath, fileName);

        await using var stream = file.OpenReadStream(_options.MaxUploadBytes, cancellationToken);
        await using var fileStream = File.Create(fullPath);
        await stream.CopyToAsync(fileStream, cancellationToken);

        return $"{PublicBasePath}/{fileName}";
    }
}
