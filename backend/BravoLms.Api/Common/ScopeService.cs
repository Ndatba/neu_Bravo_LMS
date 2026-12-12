using BravoLms.Api.Data;
using BravoLms.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Common;

/// <summary>
/// Kiểm tra phạm vi nghiệp vụ phía máy chủ (BR-05, NFR-S03, NFR-S04).
/// Vai trò cho biết "được làm loại việc gì"; phạm vi cho biết "trên đối tượng nào".
/// S1 dựng khung; S2 trở đi dùng cho GV (khóa/lớp được phân công) và NV (ghi danh của mình).
/// </summary>
public class ScopeService(AppDbContext db, ICurrentUser me)
{
    public int UserId => me.UserId ?? throw new BusinessException("Chưa đăng nhập.", StatusCodes.Status401Unauthorized);

    /// <summary>Người đang đăng nhập, hoặc null khi chạy trong tiến trình nền.</summary>
    public int? CurrentUserIdOrNull => me.UserId;
    public bool IsAdmin => me.IsInRole(RoleCodes.Admin);
    public bool IsTrainingManager => me.IsInRole(RoleCodes.TrainingManager);

    /// <summary>GV được phân công nội dung khóa đào tạo (InstructorAssignments.CourseId).</summary>
    public Task<bool> IsCourseInstructorAsync(int courseId, CancellationToken ct = default) =>
        db.InstructorAssignments.AnyAsync(a => a.UserId == UserId && a.CourseId == courseId, ct);

    /// <summary>GV được phân công lớp (InstructorAssignments.ClassId).</summary>
    public Task<bool> IsClassInstructorAsync(int classId, CancellationToken ct = default) =>
        db.InstructorAssignments.AnyAsync(a => a.UserId == UserId && a.ClassId == classId, ct);

    /// <summary>QLĐT hoặc GV phụ trách khóa; ngược lại trả 403.</summary>
    public async Task EnsureCanManageCourseAsync(int courseId, CancellationToken ct = default)
    {
        if (IsTrainingManager) return;
        if (me.IsInRole(RoleCodes.Instructor) && await IsCourseInstructorAsync(courseId, ct)) return;
        throw Forbidden();
    }

    /// <summary>QLĐT hoặc GV phụ trách lớp; ngược lại trả 403.</summary>
    public async Task EnsureCanManageClassAsync(int classId, CancellationToken ct = default)
    {
        if (IsTrainingManager) return;
        if (me.IsInRole(RoleCodes.Instructor) && await IsClassInstructorAsync(classId, ct)) return;
        throw Forbidden();
    }

    public static BusinessException Forbidden() =>
        new("Bạn không có quyền thực hiện thao tác này trên dữ liệu được chọn.", StatusCodes.Status403Forbidden, "FORBIDDEN");
}
