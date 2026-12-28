namespace LinaKids.Api.Services;

public sealed class PrivateFileStorage(IConfiguration configuration, IWebHostEnvironment environment)
{
    private const long MaxBytes = 8 * 1024 * 1024;

    public async Task<string> SaveImageAsync(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length is <= 0 or > MaxBytes)
            throw new InvalidOperationException("Each image must be between 1 byte and 8 MB.");

        var configuredRoot = configuration["Storage:PrivatePath"];
        if (string.IsNullOrWhiteSpace(configuredRoot))
            configuredRoot = Path.Combine("..", "private", "uploads");
        var root = Path.IsPathRooted(configuredRoot)
            ? configuredRoot
            : Path.GetFullPath(configuredRoot, environment.ContentRootPath);

        var header = new byte[12];
        await using var input = file.OpenReadStream();
        var count = await input.ReadAsync(header, cancellationToken);
        var detectedType = DetectImageType(header.AsSpan(0, count));
        if (detectedType is null || !string.Equals(file.ContentType, detectedType, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The uploaded file is not a valid JPEG, PNG, or WebP image.");

        Directory.CreateDirectory(root);
        var extension = detectedType switch
        {
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            "image/webp" => ".webp",
            _ => throw new InvalidOperationException("Unsupported image type.")
        };

        var name = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(root, name);
        input.Position = 0;
        try
        {
            await using var output = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await input.CopyToAsync(output, cancellationToken);
            return name;
        }
        catch
        {
            if (File.Exists(fullPath)) File.Delete(fullPath);
            throw;
        }
    }

    private static string? DetectImageType(ReadOnlySpan<byte> header)
    {
        if (header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            return "image/jpeg";
        if (header.Length >= 8 && header[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return "image/png";
        if (header.Length >= 12 &&
            header[..4].SequenceEqual("RIFF"u8) &&
            header[8..12].SequenceEqual("WEBP"u8))
            return "image/webp";
        return null;
    }

    public void DeleteIfExists(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || Path.GetFileName(name) != name) return;
        var configuredRoot = configuration["Storage:PrivatePath"];
        if (string.IsNullOrWhiteSpace(configuredRoot))
            configuredRoot = Path.Combine("..", "private", "uploads");
        var root = Path.IsPathRooted(configuredRoot)
            ? configuredRoot
            : Path.GetFullPath(configuredRoot, environment.ContentRootPath);
        var path = Path.Combine(root, name);
        if (File.Exists(path)) File.Delete(path);
    }
}
