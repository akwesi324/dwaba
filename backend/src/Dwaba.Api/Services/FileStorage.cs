using Dwaba.Api.Configuration;
using Microsoft.Extensions.Options;

namespace Dwaba.Api.Services;

/// <summary>Local-disk blob storage for produce photos. Keys are relative and validated so no
/// request can escape the root. Swap for Neon or S3 object storage without touching the controllers.</summary>
public interface IFileStorage
{
    Task<string> SaveAsync(string folder, string extension, byte[] bytes, CancellationToken ct = default);
    Stream? Open(string key);
    void Delete(string key);
}

public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(IOptions<UploadOptions> options, IHostEnvironment env)
    {
        _root = Path.IsPathRooted(options.Value.RootPath)
            ? Path.Combine(options.Value.RootPath, "media")
            : Path.Combine(env.ContentRootPath, options.Value.RootPath, "media");
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(string folder, string extension, byte[] bytes, CancellationToken ct = default)
    {
        var safeFolder = string.Concat(folder.Where(c => char.IsLetterOrDigit(c) || c is '-' or '_'));
        var ext = extension.StartsWith('.') ? extension : "." + extension;
        var key = $"{safeFolder}/{Guid.NewGuid():N}{ext}";
        var path = Path.Combine(_root, safeFolder, Path.GetFileName(key));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, bytes, ct);
        return key;
    }

    public Stream? Open(string key)
    {
        var path = Resolve(key);
        return path is not null && File.Exists(path) ? File.OpenRead(path) : null;
    }

    public void Delete(string key)
    {
        var path = Resolve(key);
        if (path is not null && File.Exists(path)) File.Delete(path);
    }

    private string? Resolve(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        var full = Path.GetFullPath(Path.Combine(_root, key.Replace('\\', '/')));
        var rootFull = Path.GetFullPath(_root) + Path.DirectorySeparatorChar;
        return full.StartsWith(rootFull, StringComparison.Ordinal) ? full : null;
    }
}
