using System.Security.Cryptography;
using LocalMind.Infrastructure.Options;
using LocalMind.Modules.Documents.Abstractions;
using Microsoft.Extensions.Options;

namespace LocalMind.Infrastructure.Storage;

public sealed class LocalFileStorage(IOptions<StorageOptions> options) : IFileStorage
{
    public async Task<StoredFileResult> SaveAsync(string relativePath, Stream content, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);

        var absolutePath = GetAbsolutePath(relativePath);
        var directoryPath = Path.GetDirectoryName(absolutePath);
        if (!string.IsNullOrWhiteSpace(directoryPath))
        {
            Directory.CreateDirectory(directoryPath);
        }

        using var destination = File.Create(absolutePath);
        using var incrementalHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[81920];
        int bytesRead;

        while ((bytesRead = await content.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken)) > 0)
        {
            incrementalHash.AppendData(buffer, 0, bytesRead);
            await destination.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
        }

        var checksum = Convert.ToHexString(incrementalHash.GetHashAndReset()).ToLowerInvariant();
        return new StoredFileResult(relativePath, checksum);
    }

    public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
    {
        _ = cancellationToken;

        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        Stream stream = File.OpenRead(GetAbsolutePath(relativePath));
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string relativePath, CancellationToken cancellationToken)
    {
        _ = cancellationToken;

        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return Task.CompletedTask;
        }

        var absolutePath = GetAbsolutePath(relativePath);
        if (File.Exists(absolutePath))
        {
            File.Delete(absolutePath);
        }

        return Task.CompletedTask;
    }

    private string GetAbsolutePath(string relativePath)
    {
        var rootPath = options.Value.RootPath;
        if (Path.IsPathRooted(rootPath))
        {
            return Path.Combine(rootPath, relativePath.Replace('/', Path.DirectorySeparatorChar));
        }

        return Path.Combine(AppContext.BaseDirectory, rootPath, relativePath.Replace('/', Path.DirectorySeparatorChar));
    }
}