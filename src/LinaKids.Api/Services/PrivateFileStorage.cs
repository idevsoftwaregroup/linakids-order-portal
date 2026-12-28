namespace LinaKids.Api.Services;

public sealed class PrivateFileStorage(IConfiguration configuration, IWebHostEnvironment environment)
{
    private static readonly HashSet<string> AllowedTypes = ["image/jpeg", "image/png", "image/webp"];
    private const long MaxBytes = 8 * 1024 * 1024;

    public async Task<string> SaveImageAsync(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length is <= 0 or > MaxBytes)
            throw new InvalidOperationException("Each image must be between 1 byte and 8 MB.");
        if (!AllowedTypes.Contains(file.ContentType))
            throw new InvalidOperationException("Only JPEG, PNG, and WebP images are accepted.");

        var root = configuration["Storage:PrivatePath"];
        if (string.IsNullOrWhiteSpace(root))
            root = Path.Combine(environment.ContentRootPath, "private-uploads");

        Directory.CreateDirectory(root);
        var extension = file.ContentType switch
        {
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            "image/webp" => ".webp",
            _ => throw new InvalidOperationException("Unsupported image type.")
        };
        var name = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(root, name);
        await using var stream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await file.CopyToAsync(stream, cancellationToken);
        return name;
    }
}
