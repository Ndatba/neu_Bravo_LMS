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

    /// <summary>Loại tệp được tải lên theo cấu hình chung (PL-06).</summary>
    public string[] AllowedExtensions => allowed.Order().ToArray();

    /// <param name="folder">Thư mục con tương đối, ví dụ <c>courses/12/v30</c>.</param>
    /// <param name="onlyExtensions">Giới hạn thêm theo ngữ cảnh (video chỉ .mp4…); phải nằm trong danh sách cấu hình chung.</param>
    public async Task<StoredFile> SaveAsync(IFormFile file, string folder, IReadOnlyCollection<string>? onlyExtensions, CancellationToken ct)
    {
        var ext = Validate(file, onlyExtensions);
        var originalName = Path.GetFileName(file.FileName);

        var relative = Path.Combine(folder, $"{Guid.NewGuid():N}{ext}").Replace('\\', '/');
        var full = Resolve(relative);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        await using (var stream = File.Create(full))
            await file.CopyToAsync(stream, ct);
        return new StoredFile(relative, originalName.Length > 255 ? originalName[^255..] : originalName, file.Length);
    }

    /// <summary>Kiểm tra kích thước và đuôi tệp (không ghi gì); trả đuôi tệp viết thường.</summary>
    public string Validate(IFormFile? file, IReadOnlyCollection<string>? onlyExtensions)
    {
        if (file is null || file.Length == 0) throw new BusinessException("Chưa chọn tệp hoặc tệp rỗng.");
        if (file.Length > maxBytes) throw new BusinessException($"Tệp vượt quá {maxBytes / 1024 / 1024} MB.");
        var ext = Path.GetExtension(Path.GetFileName(file.FileName)).ToLowerInvariant();
        if (!allowed.Contains(ext) || (onlyExtensions is not null && !onlyExtensions.Contains(ext)))
        {
            var list = onlyExtensions ?? allowed;
            throw new BusinessException($"Loại tệp không được phép. Chấp nhận: {string.Join(", ", list)}.");
        }
        // Nội dung phải khớp đuôi tệp (chặn .exe đổi đuôi — S12)
        var head = new byte[Domain.FileSignature.HeadLength];
        int read;
        using (var s = file.OpenReadStream())
            read = s.ReadAtLeast(head, head.Length, throwOnEndOfStream: false);
        if (Domain.FileSignature.Problem(ext, head.AsSpan(0, read)) is { } problem)
            throw new BusinessException(problem, code: "FILE_CONTENT_INVALID");
        return ext;
    }

    /// <summary>Xóa tệp nếu còn (chỉ dùng cho tệp chắc chắn không còn được tham chiếu, vd. phiên bản nháp bị thay tệp).</summary>
    public void Delete(string relativePath)
    {
        var full = Resolve(relativePath);
        if (File.Exists(full)) File.Delete(full);
    }

    /// <summary>Ghi nội dung có sẵn (dữ liệu mẫu) nếu tệp chưa tồn tại.</summary>
    public async Task EnsureAsync(string relativePath, byte[] content, CancellationToken ct = default)
    {
        var full = Resolve(relativePath);
        if (File.Exists(full)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        await File.WriteAllBytesAsync(full, content, ct);
    }

    /// <summary>Đường dẫn tuyệt đối của tệp; chặn đường dẫn thoát khỏi thư mục gốc.</summary>
    /// <remarks>Đường dẫn lưu luôn dùng '/'. Chặn cả '\\' và ':' vì Linux coi <c>C:\\…</c> là tên tệp thường, không phải đường dẫn tuyệt đối.</remarks>
    public string Resolve(string relativePath)
    {
        var full = Path.GetFullPath(Path.Combine(root, relativePath));
        if (relativePath.AsSpan().ContainsAny('\\', ':')
            || !full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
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
