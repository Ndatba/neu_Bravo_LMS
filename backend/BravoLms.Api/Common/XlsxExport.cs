using BravoLms.Api.Domain;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;

namespace BravoLms.Api.Common;

/// <summary>Một cột của bảng xuất: tiêu đề, cách lấy giá trị và định dạng số/ngày của Excel (null = mặc định).</summary>
public record XlsxColumn<T>(string Header, Func<T, object?> Value, string? Format = null, double Width = 0);

/// <summary>Cột đã chốt kiểu, dùng chung cho Excel và bản in PDF.</summary>
public record ReportColumn(string Header, string? Format, double Width);

/// <summary>Một bảng trong báo cáo: giá trị gốc (số là số, ngày là ngày); <c>HasTotal</c> = dòng cuối là dòng tổng.</summary>
public record ReportTable(string Title, ReportColumn[] Columns, object?[][] Rows, bool HasTotal)
{
    public static ReportTable From<T>(string title, IReadOnlyList<XlsxColumn<T>> columns, IEnumerable<T> rows, bool hasTotal = false) =>
        new(title, columns.Select(c => new ReportColumn(c.Header, c.Format, c.Width)).ToArray(),
            rows.Select(r => columns.Select(c => c.Value(r)).ToArray()).ToArray(), hasTotal);

    /// <summary>Số dòng dữ liệu, không tính dòng tổng.</summary>
    public int DataRows => Rows.Length - (HasTotal ? 1 : 0);
}

/// <summary>Một phần của báo cáo: một sheet Excel, hoặc một khối trang in (dọc/ngang).</summary>
public record ReportSection(string Name, bool Landscape, ReportTable[] Tables);

/// <summary>
/// Báo cáo theo biểu mẫu nội bộ BRAVO. Excel và bản in PDF cùng dựng từ đối tượng này nên số liệu luôn giống nhau trong một lần trích xuất.
/// </summary>
public record ReportDocument(string Code, string? Appendix, string Title, string FileName, string Period, string[] Scope, string[] Notes,
    string PreparedBy, DateTime ExtractedAt, ReportSection[] Sections)
{
    public string FullCode => Appendix is null ? Code : $"{Code} ({Appendix})";
    public int DataRows => Sections.Sum(s => s.Tables.Sum(t => t.DataRows));
}

/// <summary>Cột của bản in: <c>Numeric</c> = căn phải.</summary>
public record PrintColumn(string Header, bool Numeric);
public record PrintTable(string Title, PrintColumn[] Columns, string[][] Rows, bool HasTotal, int RowCount);
public record PrintSection(string Name, bool Landscape, PrintTable[] Tables);

/// <summary>Báo cáo đã định dạng thành chữ để xem trước khi xuất và để in ra PDF.</summary>
public record PrintReport(string Code, string? Appendix, string Title, string FileName, string Period, string[] Scope, string[] Notes,
    string PreparedBy, DateTime ExtractedAt, int RowCount, PrintSection[] Sections)
{
    public static PrintReport From(ReportDocument d, bool withRows) => new(d.Code, d.Appendix, d.Title, d.FileName, d.Period, d.Scope, d.Notes,
        d.PreparedBy, d.ExtractedAt, d.DataRows,
        d.Sections.Select(s => new PrintSection(s.Name, s.Landscape, s.Tables.Select(t => new PrintTable(t.Title,
            t.Columns.Select((c, i) => new PrintColumn(c.Header, t.Rows.Any(r => r[i] is int or long or decimal or double))).ToArray(),
            withRows ? t.Rows.Select(r => r.Select((v, i) => XlsxExport.Text(v, t.Columns[i].Format)).ToArray()).ToArray() : [],
            t.HasTotal, t.DataRows)).ToArray())).ToArray());
}

/// <summary>
/// Xuất báo cáo XLSX (FR06-06) bằng ClosedXML. Mỗi phần của báo cáo là một sheet: tiêu đề, mã biểu mẫu, kỳ, phạm vi, người lập, rồi các bảng.
/// Sheet một bảng có cố định dòng đầu và bộ lọc; mọi sheet đặt sẵn khổ A4, hướng giấy, lặp dòng tiêu đề và số trang khi in.
/// Kiểu dữ liệu nhất quán: số là số, ngày là ngày (giờ VN), không ghép chuỗi, không gộp ô.
/// </summary>
public static class XlsxExport
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public const string DateFormat = "dd/MM/yyyy";
    public const string DateTimeFormat = "dd/MM/yyyy HH:mm";
    public const string PercentFormat = "0.0";
    public const string ScoreFormat = "0.##";

    private static readonly System.Globalization.CultureInfo Vi = System.Globalization.CultureInfo.GetCultureInfo("vi-VN");

    public static byte[] Build(ReportDocument doc)
    {
        using var wb = new XLWorkbook();
        wb.Properties.Title = doc.Title;
        wb.Properties.Author = doc.PreparedBy;
        foreach (var section in doc.Sections) WriteSection(wb, doc, section);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static void WriteSection(XLWorkbook wb, ReportDocument doc, ReportSection section)
    {
        var ws = wb.AddWorksheet(section.Name.Length > 31 ? section.Name[..31] : section.Name);
        ws.Cell(1, 1).Value = "BRAVO – BÁO CÁO NỘI BỘ";
        ws.Cell(1, 1).Style.Font.SetBold().Font.SetFontColor(XLColor.FromHtml("#0F766E"));
        ws.Cell(2, 1).Value = doc.Title.ToUpper(Vi);
        ws.Cell(2, 1).Style.Font.SetBold().Font.SetFontSize(14);
        var r = 3;
        string[] lines =
        [
            $"Mã biểu mẫu: {doc.FullCode}", doc.Period, .. doc.Scope, $"Người lập: {doc.PreparedBy}",
            $"Thời điểm trích xuất: {ToLocal(doc.ExtractedAt):dd/MM/yyyy HH:mm} (giờ Việt Nam)", .. doc.Notes,
        ];
        foreach (var line in lines) ws.Cell(r++, 1).Value = line;

        var single = section.Tables.Length == 1;
        var widths = new Dictionary<int, double>();
        var columnCount = 1;
        foreach (var table in section.Tables)
        {
            r++;
            if (!single)
            {
                ws.Cell(r, 1).Value = table.Title;
                ws.Cell(r++, 1).Style.Font.SetBold().Font.SetFontSize(12);
            }
            var headerRow = r;
            for (var c = 0; c < table.Columns.Length; c++)
            {
                ws.Cell(headerRow, c + 1).Value = table.Columns[c].Header;
                var width = table.Columns[c].Width > 0 ? table.Columns[c].Width : Math.Clamp(table.Columns[c].Header.Length + 4, 10, 40);
                widths[c + 1] = Math.Max(widths.GetValueOrDefault(c + 1), width);
            }
            ws.Range(headerRow, 1, headerRow, table.Columns.Length).Style
                .Font.SetBold().Fill.SetBackgroundColor(XLColor.FromHtml("#E6F2F1")).Alignment.SetWrapText().Alignment.SetVertical(XLAlignmentVerticalValues.Center);
            foreach (var row in table.Rows)
            {
                r++;
                for (var c = 0; c < table.Columns.Length; c++)
                {
                    var cell = ws.Cell(r, c + 1);
                    SetValue(cell, row[c]);
                    if (table.Columns[c].Format is { } fmt) cell.Style.NumberFormat.Format = fmt;
                }
            }
            if (table.HasTotal) ws.Range(r, 1, r, table.Columns.Length).Style.Font.SetBold();
            ws.Range(headerRow, 1, r, table.Columns.Length).Style.Border.SetInsideBorder(XLBorderStyleValues.Hair)
                .Border.SetOutsideBorder(XLBorderStyleValues.Thin);
            if (single)
            {
                // Dòng tổng nằm ngoài vùng lọc để lọc/sắp xếp không xáo nó vào dữ liệu
                var last = table.HasTotal ? r - 1 : r;
                if (last > headerRow) ws.Range(headerRow, 1, last, table.Columns.Length).SetAutoFilter();
                ws.SheetView.FreezeRows(headerRow);
                ws.PageSetup.SetRowsToRepeatAtTop(headerRow, headerRow);
            }
            columnCount = Math.Max(columnCount, table.Columns.Length);
            r++;
        }
        foreach (var (c, w) in widths) ws.Column(c).Width = w;

        ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
        ws.PageSetup.PageOrientation = section.Landscape ? XLPageOrientation.Landscape : XLPageOrientation.Portrait;
        ws.PageSetup.FitToPages(1, 0);
        ws.PageSetup.PrintAreas.Add(1, 1, Math.Max(r - 1, 1), columnCount);
        ws.PageSetup.Footer.Left.AddText(doc.FullCode);
        ws.PageSetup.Footer.Right.AddText("Trang ");
        ws.PageSetup.Footer.Right.AddText(XLHFPredefinedText.PageNumber);
        ws.PageSetup.Footer.Right.AddText("/");
        ws.PageSetup.Footer.Right.AddText(XLHFPredefinedText.NumberOfPages);
    }

    public static FileContentResult File(byte[] bytes, string baseName) =>
        new(bytes, ContentType) { FileDownloadName = $"{baseName}.xlsx" };

    /// <summary>Thời điểm UTC → giờ Việt Nam để ghi vào ô ngày giờ (Excel không có múi giờ).</summary>
    public static DateTime ToLocal(DateTime utc) => DateTime.SpecifyKind(utc + ClassRules.LocalOffset, DateTimeKind.Unspecified);

    /// <summary>Giá trị thành chữ cho bản in, cùng định dạng với Excel; không có giá trị → dấu gạch.</summary>
    public static string Text(object? value, string? format) => value switch
    {
        null or "" => "—",
        string s => s,
        bool b => b ? "Có" : "Không",
        DateOnly d => d.ToString(DateFormat, Vi),
        DateTime dt => (dt.Kind == DateTimeKind.Utc ? ToLocal(dt) : dt).ToString(format ?? DateTimeFormat, System.Globalization.CultureInfo.InvariantCulture),
        IFormattable f => f.ToString(format ?? "#,##0.##", Vi),
        _ => value.ToString() ?? "",
    };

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
