using System.Text;

namespace BravoLms.Tests;

/// <summary>Nội dung tệp thử có chữ ký đúng định dạng (máy chủ kiểm tra magic bytes từ S12).</summary>
public static class TestFiles
{
    public static byte[] Pdf(string body = "") => Encoding.UTF8.GetBytes("%PDF-1.4\n" + body);

    /// <summary>Hộp <c>ftyp</c> tối thiểu của MP4, đệm tới <paramref name="size"/> byte.</summary>
    public static byte[] Mp4(int size = 1024)
    {
        var bytes = new byte[Math.Max(size, 16)];
        new byte[] { 0, 0, 0, 0x18 }.CopyTo(bytes, 0);
        "ftypisom"u8.ToArray().CopyTo(bytes, 4);
        return bytes;
    }

    /// <summary>Theo đuôi tệp: .pdf/.mp4 có chữ ký hợp lệ, đuôi khác giữ nguyên văn bản.</summary>
    public static byte[] For(string fileName, string body) => Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".pdf" => Pdf(body),
        ".mp4" => Mp4(),
        _ => Encoding.UTF8.GetBytes(body),
    };
}
