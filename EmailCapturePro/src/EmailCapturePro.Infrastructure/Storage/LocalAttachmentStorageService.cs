using EmailCapturePro.Application.Abstractions;
using EmailCapturePro.Application.Options;
using Microsoft.Extensions.Options;

namespace EmailCapturePro.Infrastructure.Storage;

public class LocalAttachmentStorageService : IAttachmentStorageService
{
    private readonly string _basePath;

    public LocalAttachmentStorageService(IOptions<EmailCaptureOptions> options)
    {
        _basePath = Path.GetFullPath(options.Value.TempStoragePath);
        Directory.CreateDirectory(_basePath);
    }

    public async Task<string> SaveAsync(Stream content, string fileName, CancellationToken cancellationToken = default)
    {
        var safeName = Path.GetFileName(fileName);
        var uniqueName = $"{DateTime.UtcNow:yyyyMMddHHmmssfff}_{Guid.NewGuid():N}_{safeName}";
        var fullPath = Path.Combine(_basePath, uniqueName);
        await using var file = File.Create(fullPath);
        await content.CopyToAsync(file, cancellationToken);
        return fullPath;
    }

    public Task DeleteAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (File.Exists(filePath))
            File.Delete(filePath);
        return Task.CompletedTask;
    }

    public Task<Stream> OpenReadAsync(string filePath, CancellationToken cancellationToken = default) =>
        Task.FromResult<Stream>(File.OpenRead(filePath));
}
