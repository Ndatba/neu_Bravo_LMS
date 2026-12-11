namespace BravoLms.Api.Common;

public record StoredFile(string RelativePath, string FileName, long SizeBytes);

/// <summary>
/// Lưu tệp người dùng tải lên ra ổ đĩa (NFR-S07): tên ngẫu nhiên, kiểm tra đuôi và kích thước theo cấu hình,
/// thư mục gốc nằm ngoài wwwroot nên chỉ tải được qua API có kiểm tra quyền. Không bao giờ thực thi tệp.
/// </summary>
public class FileStorage
{
    private readonly string root;
    private readonly long maxBytes;
    private readonly HashSet<string> allowed;

    public FileStorage(IConfiguration config, IWebHostEnvironment env)
    {
        var configured = config.GetValue("Storage:RootPath", "storage")!;
        root = Path.GetFullPath(Path.IsPathRooted(configured) ? configured : Path.Combine(env.ContentRootPath, configured));
        maxBytes = config.GetValue("Storage:MaxUploadMb", 500) * 1024L * 1024L;
        allowed = (config.GetSection("Storage:AllowedExtensions").Get<string[]>() ?? [])
            .Select(e => e.ToLowerInvariant()).ToHashSet();
    }

    public long MaxBytes => maxBytes;

    /// <param name="folder">Thư mục con tương đối, ví dụ <c>courses/12/v30</c>.</param>
    /// <param name="onlyExtensions">Giới hạn thêm theo ngữ cảnh (video chỉ .mp4…); phải nằm trong danh sách cấu hình chung.</param>
    public async Task<StoredFile> SaveAsync(IFormFile file, string folder, IReadOnlyCollection<string>? onlyExtensions, CancellationToken ct)
    {
        if (file.Length == 0) throw new BusinessException("Tệp rỗng.");
        if (file.Length > maxBytes) throw new BusinessException($"Tệp vượt quá {maxBytes / 1024 / 1024} MB.");

        var originalName = Path.GetFileName(file.FileName);
        var ext = Path.GetExtension(originalName).ToLowerInvariant();
        if (!allowed.Contains(ext) || (onlyExtensions is not null && !onlyExtensions.Contains(ext)))
        {
            var list = onlyExtensions ?? allowed;
            throw new BusinessException($"Loại tệp không được phép. Chấp nhận: {string.Join(", ", list)}.");
        }

        var relative = Path.Combine(folder, $"{Guid.NewGuid():N}{ext}").Replace('\\', '/');
        var full = Resolve(relative);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        await using (var stream = File.Create(full))
            await file.CopyToAsync(stream, ct);
        return new StoredFile(relative, originalName.Length > 255 ? originalName[^255..] : originalName, file.Length);
    }

    /// <summary>Đường dẫn tuyệt đối của tệp; chặn đường dẫn thoát khỏi thư mục gốc.</summary>
    public string Resolve(string relativePath)
    {
        var full = Path.GetFullPath(Path.Combine(root, relativePath));
        if (!full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new BusinessException("Đường dẫn tệp không hợp lệ.", StatusCodes.Status400BadRequest);
        return full;
    }

    public bool Exists(string relativePath) => File.Exists(Resolve(relativePath));

    public static string ContentType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".mp4" => "video/mp4",
        ".pdf" => "application/pdf",
        ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".zip" => "application/zip",
        _ => "application/octet-stream",
    };
}
