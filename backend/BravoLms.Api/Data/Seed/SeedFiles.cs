using System.Text;
using BravoLms.Api.Common;

namespace BravoLms.Api.Data.Seed;

/// <summary>
/// Tệp mẫu cho dữ liệu demo: dữ liệu mẫu tham chiếu đường dẫn <c>seed/…</c> nhưng thư mục storage không nằm trong git.
/// Chỉ tạo tệp còn thiếu (một PDF nhỏ cho tài liệu kho); video mẫu không sinh được nên vẫn báo "tệp không còn".
/// </summary>
public static class SeedFiles
{
    public static Task EnsureAsync(FileStorage storage, CancellationToken ct = default) =>
        storage.EnsureAsync("seed/quy-trinh-trien-khai.pdf", Pdf(
            "QUY TRINH TRIEN KHAI DU AN ERP (tai lieu mau)",
            "1. Khao sat hien trang va yeu cau",
            "2. Cau hinh he thong va chuyen doi du lieu",
            "3. Dao tao nguoi dung",
            "4. Chay thu, nghiem thu va ban giao",
            "Tai lieu sinh tu dong cho moi truong phat trien BRAVO LMS."), ct);

    /// <summary>PDF một trang, chữ ASCII, phông Helvetica — đủ để thử xem trước/tải về.</summary>
    public static byte[] Pdf(params string[] lines)
    {
        var text = new StringBuilder("BT /F1 14 Tf 60 780 Td 18 TL\n");
        foreach (var line in lines)
            text.Append('(').Append(line.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)")).Append(") Tj T*\n");
        text.Append("ET");
        var stream = text.ToString();

        string[] objects =
        [
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
            $"<< /Length {Encoding.ASCII.GetByteCount(stream)} >>\nstream\n{stream}\nendstream",
        ];

        var sb = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        for (var i = 0; i < objects.Length; i++)
        {
            offsets.Add(Encoding.ASCII.GetByteCount(sb.ToString()));
            sb.Append($"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
        }
        var xref = Encoding.ASCII.GetByteCount(sb.ToString());
        sb.Append($"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) sb.Append($"{o:D10} 00000 n \n");
        sb.Append($"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(sb.ToString());
    }
}
