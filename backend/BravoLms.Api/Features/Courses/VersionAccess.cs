using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Courses;

/// <summary>
/// Nạp phiên bản khóa đào tạo kèm kiểm tra phạm vi (QLĐT hoặc GV phụ trách) và khóa sửa:
/// chỉ phiên bản Nháp được sửa; phiên bản Chờ duyệt/Đã xuất bản/Lưu trữ là bất biến (409 VERSION_LOCKED).
/// </summary>
public class VersionAccess(AppDbContext db, ScopeService scope)
{
    public async Task<CourseVersion> LoadAsync(int vid, bool forEdit, CancellationToken ct)
    {
        var v = await db.CourseVersions.SingleOrDefaultAsync(x => x.CourseVersionId == vid, ct)
                ?? throw new BusinessException("Không tìm thấy phiên bản.", StatusCodes.Status404NotFound);
        await scope.EnsureCanManageCourseAsync(v.CourseId, ct);
        if (forEdit) EnsureDraft(v);
        return v;
    }

    public static void EnsureDraft(CourseVersion v)
    {
        if (v.Status == VersionStatus.Draft) return;
        throw new BusinessException(v.Status == VersionStatus.Pending
            ? "Phiên bản đang chờ duyệt, không sửa được."
            : "Phiên bản đã xuất bản hoặc lưu trữ không được sửa; hãy tạo phiên bản mới.", StatusCodes.Status409Conflict, "VERSION_LOCKED");
    }

    /// <summary>Hoạt động thuộc phiên bản mà người dùng quản lý được.</summary>
    public async Task<LearningActivity> LoadActivityAsync(int activityId, bool forEdit, CancellationToken ct)
    {
        var a = await db.LearningActivities.SingleOrDefaultAsync(x => x.ActivityId == activityId, ct)
                ?? throw new BusinessException("Không tìm thấy hoạt động.", StatusCodes.Status404NotFound);
        await LoadAsync(a.CourseVersionId, forEdit, ct);
        return a;
    }
}
