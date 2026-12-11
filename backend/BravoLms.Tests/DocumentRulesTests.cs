using BravoLms.Api.Domain;
using FluentAssertions;

namespace BravoLms.Tests;

/// <summary>Kiểm thử đơn vị quy tắc kho tài liệu: phạm vi truy cập (FR02-13), quyền xem/quản lý, chuyển trạng thái.</summary>
public class DocumentRulesTests
{
    private const int TrienKhai = 2, LapTrinh = 3;
    private static readonly ViewerFacts NvTrienKhai = new(10, TrienKhai, [RoleCodes.Employee]);
    private static readonly ViewerFacts NvLapTrinh = new(11, LapTrinh, [RoleCodes.Employee]);
    private static readonly ViewerFacts GvOwner = new(20, LapTrinh, [RoleCodes.Instructor, RoleCodes.Employee]);
    private static readonly ViewerFacts GvOther = new(21, LapTrinh, [RoleCodes.Instructor, RoleCodes.Employee]);
    private static readonly ViewerFacts Qldt = new(30, 1, [RoleCodes.TrainingManager]);

    private static DocumentFacts Doc(string status = DocumentStatus.Published, string visibility = Visibility.Restricted,
        int[]? depts = null, string[]? roles = null) =>
        new(status, visibility, GvOwner.UserId, depts ?? [], roles ?? []);

    [Theory(DisplayName = "Phạm vi truy cập: RESTRICTED phải có phòng ban hoặc vai trò; vai trò phải hợp lệ")]
    [InlineData("ALL", 0, 0, true)]
    [InlineData("RESTRICTED", 1, 0, true)]
    [InlineData("RESTRICTED", 0, 1, true)]
    [InlineData("RESTRICTED", 0, 0, false)]
    [InlineData("PUBLIC", 0, 0, false)]
    public void Access_validation(string visibility, int depts, int roles, bool valid)
    {
        var d = Enumerable.Range(1, depts).ToList();
        var r = Enumerable.Repeat(RoleCodes.Instructor, roles).ToList();
        (DocumentRules.ValidateAccess(visibility, d, r) is null).Should().Be(valid);
        DocumentRules.ValidateAccess("ALL", [], ["BOSS"]).Should().NotBeNull();
    }

    [Fact(DisplayName = "Quyền xem: ALL cho mọi người; RESTRICTED theo phòng ban HOẶC vai trò")]
    public void View_rules_published()
    {
        DocumentRules.CanView(Doc(visibility: Visibility.All_), NvLapTrinh).Should().BeTrue();

        var byDept = Doc(depts: [TrienKhai]);
        DocumentRules.CanView(byDept, NvTrienKhai).Should().BeTrue();
        DocumentRules.CanView(byDept, NvLapTrinh).Should().BeFalse();
        DocumentRules.CanView(byDept, GvOther).Should().BeFalse("GV không phải người tạo, khác phòng ban");

        var byRole = Doc(roles: [RoleCodes.Instructor]);
        DocumentRules.CanView(byRole, GvOther).Should().BeTrue();
        DocumentRules.CanView(byRole, NvTrienKhai).Should().BeFalse();

        var both = Doc(depts: [TrienKhai], roles: [RoleCodes.Instructor]);
        DocumentRules.CanView(both, NvTrienKhai).Should().BeTrue();
        DocumentRules.CanView(both, GvOther).Should().BeTrue();
        DocumentRules.CanView(both, NvLapTrinh).Should().BeFalse();
    }

    [Theory(DisplayName = "Quyền xem: tài liệu chưa công bố chỉ người quản lý thấy")]
    [InlineData("DRAFT")]
    [InlineData("PENDING")]
    [InlineData("UNPUBLISHED")]
    public void View_rules_not_published(string status)
    {
        var d = Doc(status, Visibility.All_);
        DocumentRules.CanView(d, NvTrienKhai).Should().BeFalse();
        DocumentRules.CanView(d, GvOther).Should().BeFalse();
        DocumentRules.CanView(d, GvOwner).Should().BeTrue();
        DocumentRules.CanView(d, Qldt).Should().BeTrue();
    }

    [Fact(DisplayName = "Quản lý: QLĐT mọi tài liệu; GV chỉ tài liệu mình tạo; NV không quản lý")]
    public void Manage_rules()
    {
        var d = Doc();
        DocumentRules.CanManage(d, Qldt).Should().BeTrue();
        DocumentRules.CanManage(d, GvOwner).Should().BeTrue();
        DocumentRules.CanManage(d, GvOther).Should().BeFalse();
        // Người tạo đã mất vai trò GV thì không còn quản lý
        DocumentRules.CanManage(d, GvOwner with { Roles = [RoleCodes.Employee] }).Should().BeFalse();
    }

    [Theory(DisplayName = "Trạng thái tài liệu khi gửi duyệt / trả về / duyệt")]
    [InlineData("DRAFT", "PENDING", "DRAFT", "PUBLISHED")]
    [InlineData("PUBLISHED", "PUBLISHED", "PUBLISHED", "PUBLISHED")]
    [InlineData("UNPUBLISHED", "UNPUBLISHED", "UNPUBLISHED", "UNPUBLISHED")]
    public void Status_transitions(string current, string afterSubmit, string afterReturnFromSubmit, string afterApprove)
    {
        var submitted = DocumentRules.StatusAfterSubmit(current);
        submitted.Should().Be(afterSubmit);
        DocumentRules.StatusAfterReturn(submitted).Should().Be(afterReturnFromSubmit);
        DocumentRules.StatusAfterApprove(submitted).Should().Be(afterApprove);
    }

    [Fact(DisplayName = "Tìm kiếm và từ khóa: tách từ, bỏ trùng, chuẩn hóa dấu phẩy")]
    public void Search_terms_and_keywords()
    {
        DocumentRules.SearchTerms("  quy   trình  Quy ").Should().Equal("quy", "trình");
        DocumentRules.SearchTerms(null).Should().BeEmpty();
        DocumentRules.NormalizeKeywords(" ERP,kho ,, erp, Kho bãi ").Should().Be("ERP, kho, Kho bãi");
        DocumentRules.NormalizeKeywords(" , ").Should().BeNull();
    }
}
