using Hader.Application.Interfaces;
using Hader.Domain.Common;
using Microsoft.Extensions.Configuration;

namespace Hader.Infrastructure.Storage;

public sealed class LocalPrivateFileStorage : IPrivateFileStorage
{
    private const int MaxFileBytes = 5 * 1024 * 1024;
    private readonly string _rootPath;

    public LocalPrivateFileStorage(IConfiguration configuration)
    {
        var configured = configuration["PrivateStorage:RootPath"];
        _rootPath = string.IsNullOrWhiteSpace(configured)
            ? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "App_Data", "private-files"))
            : Path.GetFullPath(configured);

        Directory.CreateDirectory(_rootPath);
    }

    public async Task<StoredFileMetadata> SaveValidatedFileAsync(
        Stream content,
        string originalFileName,
        bool allowPdf,
        CancellationToken cancellationToken = default)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        long total = 0;

        while ((read = await content.ReadAsync(chunk.AsMemory(0, chunk.Length), cancellationToken)) > 0)
        {
            total += read;
            if (total > MaxFileBytes)
            {
                throw AppException.BadRequest(ErrorCodes.FileTooLarge, "Attachment exceeds the 5 MB size limit.");
            }

            await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
        }

        if (total == 0)
        {
            throw AppException.BadRequest(ErrorCodes.InvalidFileType, "Uploaded file is empty.");
        }

        var bytes = buffer.ToArray();
        var (ext, contentType) = DetectContentType(bytes, allowPdf);

        var safeName = Path.GetFileName(originalFileName);
        if (string.IsNullOrWhiteSpace(safeName))
        {
            safeName = $"file{ext}";
        }

        var relativePath = $"{Guid.NewGuid():N}{ext}";
        var fullPath = ResolveSafePath(relativePath);
        await File.WriteAllBytesAsync(fullPath, bytes, cancellationToken);

        return new StoredFileMetadata(relativePath, safeName, contentType);
    }

    public Task<Stream?> OpenReadAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveSafePath(relativePath);
        if (!File.Exists(fullPath))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Task.FromResult<Stream?>(stream);
    }

    public Task DeleteAsync(string? relativePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return Task.CompletedTask;
        }

        var fullPath = ResolveSafePath(relativePath);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    private string ResolveSafePath(string relativePath)
    {
        var fileOnly = Path.GetFileName(relativePath);
        var combined = Path.GetFullPath(Path.Combine(_rootPath, fileOnly));
        if (!combined.StartsWith(_rootPath, StringComparison.OrdinalIgnoreCase))
        {
            throw AppException.BadRequest(ErrorCodes.InvalidFileType, "Invalid file path.");
        }

        return combined;
    }

    private static (string Ext, string ContentType) DetectContentType(byte[] data, bool allowPdf)
    {
        // JPEG: FF D8 FF
        if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
        {
            return (".jpg", "image/jpeg");
        }

        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (data.Length >= 8 &&
            data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47 &&
            data[4] == 0x0D && data[5] == 0x0A && data[6] == 0x1A && data[7] == 0x0A)
        {
            return (".png", "image/png");
        }

        // PDF: %PDF-
        if (allowPdf && data.Length >= 5 &&
            data[0] == 0x25 && data[1] == 0x50 && data[2] == 0x44 && data[3] == 0x46 && data[4] == 0x2D)
        {
            return (".pdf", "application/pdf");
        }

        throw AppException.BadRequest(
            ErrorCodes.InvalidFileType,
            allowPdf
                ? "Unsupported file content. Only PDF, JPG, and PNG files are allowed."
                : "Unsupported image content. Only JPG and PNG images are allowed.");
    }
}
