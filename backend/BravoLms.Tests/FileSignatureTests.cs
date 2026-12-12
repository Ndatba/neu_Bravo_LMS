using System.Text;
using BravoLms.Api.Domain;
using FluentAssertions;

namespace BravoLms.Tests;

/// <summary>Test đơn vị S12 — nội dung tệp phải khớp đuôi tệp (NFR-S07).</summary>
public class FileSignatureTests
{
    private static readonly byte[] Exe = [0x4D, 0x5A, 0x90, 0x00, 0x03, 0, 0, 0, 0x04, 0, 0, 0];

    [Theory(DisplayName = "Tệp .exe đổi sang mọi đuôi được phép đều bị chặn")]
    [InlineData(".pdf")] [InlineData(".mp4")] [InlineData(".docx")] [InlineData(".xlsx")]
    [InlineData(".pptx")] [InlineData(".zip")] [InlineData(".png")] [InlineData(".jpg")] [InlineData(".txt")]
    public void Renamed_executable_is_rejected(string ext) =>
        FileSignature.Problem(ext, Exe).Should().Contain("Tệp chương trình");

    [Fact(DisplayName = "Tệp ELF và script có shebang bị chặn")]
    public void Other_executables_are_rejected()
    {
        FileSignature.IsExecutable([0x7F, 0x45, 0x4C, 0x46, 2]).Should().BeTrue();
        FileSignature.IsExecutable(Encoding.ASCII.GetBytes("#!/bin/sh")).Should().BeTrue();
        FileSignature.IsExecutable([]).Should().BeFalse();
    }

    [Fact(DisplayName = "Nội dung đúng định dạng được nhận")]
    public void Valid_heads_are_accepted()
    {
        byte[] zip = [0x50, 0x4B, 0x03, 0x04, 0x14, 0];
        FileSignature.Problem(".pdf", TestFiles.Pdf("x")).Should().BeNull();
        FileSignature.Problem(".pdf", [0xEF, 0xBB, 0xBF, .. TestFiles.Pdf()]).Should().BeNull("PDF có BOM ở đầu vẫn hợp lệ");
        FileSignature.Problem(".mp4", TestFiles.Mp4()).Should().BeNull();
        foreach (var ext in new[] { ".zip", ".docx", ".xlsx", ".pptx" }) FileSignature.Problem(ext, zip).Should().BeNull(ext);
        FileSignature.Problem(".png", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0]).Should().BeNull();
        FileSignature.Problem(".jpg", [0xFF, 0xD8, 0xFF, 0xE0]).Should().BeNull();
    }

    [Theory(DisplayName = "Đổi đuôi giữa các loại tệp hoặc tệp quá ngắn bị từ chối")]
    [InlineData(".pdf", "<html><script>alert(1)</script>")]
    [InlineData(".png", "%PDF-1.4")]
    [InlineData(".docx", "%PDF-1.4")]
    [InlineData(".mp4", "ftyp")]
    [InlineData(".jpg", "x")]
    public void Mismatched_content_is_rejected(string ext, string body) =>
        FileSignature.Problem(ext, Encoding.UTF8.GetBytes(body)).Should().Contain(ext);
}
