using BravoLms.Api.Domain;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;

namespace BravoLms.Api.Common;

/// <summary>Một cột của bảng xuất: tiêu đề, cách lấy giá trị và định dạng số/ngày của Excel (null = mặc định).</summary>
public record XlsxColumn<T>(string Header, Func<T, object?> Value, string? Format = null, double Width = 0);

/// <summary>
/// Xuất báo cáo XLSX (FR06-06) bằng ClosedXML: dòng tiêu đề báo cáo, các dòng mô tả bộ lọc đang áp dụng, bảng có tiêu đề cột
/// (in đậm, cố định khi cuộn, có bộ lọc) và kiểu dữ liệu nhất quán — số là số, ngày là ngày (giờ VN), không ghép chuỗi.
/// </summary>
public static class XlsxExport
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public const string DateFormat = "dd/MM/yyyy";
    public const string DateTimeFormat = "dd/MM/yyyy HH:mm";
    public const string PercentFormat = "0.0";
    public const string ScoreFormat = "0.##";

    public static byte[] Build<T>(string sheetName, string title, IEnumerable<string> filterLines,
        IReadOnlyList<XlsxColumn<T>> columns, IEnumerable<T> rows)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet(sheetName.Length > 31 ? sheetName[..31] : sheetName);
        ws.Cell(1, 1).Value = title;
        ws.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14);
        var r = 2;
        foreach (var line in filterLines.Append($"Xuất lúc: {ToLocal(DateTime.UtcNow):dd/MM/yyyy HH:mm} (giờ Việt Nam)"))
            ws.Cell(r++, 1).Value = line;
        r++;
        var headerRow = r;
        for (var c = 0; c < columns.Count; c++)
            ws.Cell(headerRow, c + 1).Value = columns[c].Header;
        var header = ws.Range(headerRow, 1, headerRow, columns.Count);
        header.Style.Font.SetBold().Fill.SetBackgroundColor(XLColor.FromHtml("#E6F4FF"));

        foreach (var row in rows)
        {
            r++;
            for (var c = 0; c < columns.Count; c++)
            {
                var cell = ws.Cell(r, c + 1);
                SetValue(cell, columns[c].Value(row));
                if (columns[c].Format is { } fmt) cell.Style.NumberFormat.Format = fmt;
            }
        }
        if (r > headerRow) ws.Range(headerRow, 1, r, columns.Count).SetAutoFilter();
        ws.SheetView.FreezeRows(headerRow);
        for (var c = 0; c < columns.Count; c++)
        {
            if (columns[c].Width > 0) ws.Column(c + 1).Width = columns[c].Width;
            else ws.Column(c + 1).Width = Math.Clamp(columns[c].Header.Length + 4, 10, 40);
        }
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public static FileContentResult File(byte[] bytes, string baseName) =>
        new(bytes, ContentType) { FileDownloadName = $"{baseName}-{ToLocal(DateTime.UtcNow):yyyyMMdd-HHmm}.xlsx" };

    /// <summary>Thời điểm UTC → giờ Việt Nam để ghi vào ô ngày giờ (Excel không có múi giờ).</summary>
    public static DateTime ToLocal(DateTime utc) => DateTime.SpecifyKind(utc + ClassRules.LocalOffset, DateTimeKind.Unspecified);

    private static void SetValue(IXLCell cell, object? value)
    {
        switch (value)
        {
            case null: cell.Value = Blank.Value; break;
            case string s: cell.Value = s; break;
            case int i: cell.Value = i; break;
            case long l: cell.Value = l; break;
            case decimal d: cell.Value = d; break;
            case double db: cell.Value = db; break;
            case bool b: cell.Value = b ? "Có" : "Không"; break;
            case DateOnly d0: cell.Value = d0.ToDateTime(TimeOnly.MinValue); break;
            case DateTime dt: cell.Value = dt.Kind == DateTimeKind.Utc ? ToLocal(dt) : dt; break;
            default: cell.Value = value.ToString(); break;
        }
    }
}
