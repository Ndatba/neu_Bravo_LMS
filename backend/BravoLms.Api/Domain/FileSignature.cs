namespace BravoLms.Api.Domain;

/// <summary>
/// Kiểm tra nội dung đầu tệp khớp đuôi tệp (NFR-S07, S12 — tệp <c>.exe</c> đổi đuôi thành <c>.pdf</c> bị chặn).
/// Chỉ đọc vài byte đầu ("magic bytes"), không phân tích toàn bộ tệp. Hàm thuần, có test đơn vị.
/// Loại tệp có trong cấu hình nhưng chưa có chữ ký ở đây thì chỉ chặn tệp thực thi.
/// </summary>
public static class FileSignature
{
    /// <summary>Số byte đầu cần đọc để kiểm tra.</summary>
    public const int HeadLength = 1024;

    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] Jpg = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] Zip = [0x50, 0x4B, 0x03, 0x04];
    private static readonly byte[] ZipEmpty = [0x50, 0x4B, 0x05, 0x06];
    private static readonly byte[] Pdf = "%PDF-"u8.ToArray();
    private static readonly byte[] Ftyp = "ftyp"u8.ToArray();
    private static readonly byte[] Elf = [0x7F, 0x45, 0x4C, 0x46];

    /// <summary>Lý do từ chối, hoặc null nếu nội dung hợp lệ với đuôi <paramref name="extension"/> (viết thường, có dấu chấm).</summary>
    public static string? Problem(string extension, ReadOnlySpan<byte> head)
    {
        if (IsExecutable(head)) return "Tệp chương trình không được phép tải lên (kể cả khi đã đổi đuôi tệp).";
        var ok = extension switch
        {
            ".pdf" => head[..Math.Min(head.Length, HeadLength)].IndexOf(Pdf) >= 0, // đặc tả PDF cho phép vài byte rác trước %PDF-
            ".png" => head.StartsWith(Png),
            ".jpg" or ".jpeg" => head.StartsWith(Jpg),
            ".zip" or ".docx" or ".xlsx" or ".pptx" => head.StartsWith(Zip) || head.StartsWith(ZipEmpty),
            ".mp4" => head.Length >= 12 && head.Slice(4, 4).SequenceEqual(Ftyp),
            _ => true,
        };
        return ok ? null : $"Nội dung tệp không đúng định dạng {extension} (tệp bị đổi đuôi hoặc hỏng).";
    }

    /// <summary>Tệp thực thi Windows (MZ), Linux (ELF) hoặc script có shebang.</summary>
    public static bool IsExecutable(ReadOnlySpan<byte> head) =>
        head.StartsWith("MZ"u8) || head.StartsWith(Elf) || head.StartsWith("#!"u8);
}
