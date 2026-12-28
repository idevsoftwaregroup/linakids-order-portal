using LinaKids.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Xunit;

namespace LinaKids.Api.Tests;

public sealed class PrivateFileStorageTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "linakids-tests", Guid.NewGuid().ToString("N"));
    private readonly PrivateFileStorage _storage;

    public PrivateFileStorageTests()
    {
        Directory.CreateDirectory(_root);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Storage:PrivatePath"] = _root })
            .Build();
        _storage = new PrivateFileStorage(configuration, new TestEnvironment(_root));
    }

    [Fact]
    public async Task SavesSupportedJpegWithGeneratedPrivateName()
    {
        var bytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xD9, 0x01, 0x02 };
        var file = CreateFile(bytes, "image/jpeg");

        var savedName = await _storage.SaveImageAsync(file, CancellationToken.None);

        Assert.EndsWith(".jpg", savedName);
        Assert.Equal(savedName, Path.GetFileName(savedName));
        Assert.NotEqual("customer-upload.jpg", savedName);
        Assert.Equal(bytes, await File.ReadAllBytesAsync(Path.Combine(_root, savedName)));
    }

    [Fact]
    public async Task RejectsSpoofedContentType()
    {
        var file = CreateFile(new byte[] { 0xFF, 0xD8, 0xFF, 0xD9 }, "image/png");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _storage.SaveImageAsync(file, CancellationToken.None));

        Assert.Empty(Directory.GetFiles(_root));
    }

    [Fact]
    public async Task RejectsUnknownFileSignature()
    {
        var file = CreateFile("not-an-image"u8.ToArray(), "image/jpeg");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _storage.SaveImageAsync(file, CancellationToken.None));

        Assert.Empty(Directory.GetFiles(_root));
    }

    [Fact]
    public async Task RejectsEmptyAndOversizedFiles()
    {
        var empty = CreateFile([], "image/jpeg");
        var tooLarge = CreateFile(new byte[8 * 1024 * 1024 + 1], "image/jpeg");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _storage.SaveImageAsync(empty, CancellationToken.None));
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _storage.SaveImageAsync(tooLarge, CancellationToken.None));

        Assert.Empty(Directory.GetFiles(_root));
    }

    private static IFormFile CreateFile(byte[] bytes, string contentType)
    {
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", "customer-upload.bin")
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    private sealed class TestEnvironment(string root) : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "LinaKids.Api.Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = root;
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
