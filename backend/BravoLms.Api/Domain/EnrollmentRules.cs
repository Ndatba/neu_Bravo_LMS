namespace BravoLms.Api.Domain;

/// <summary>Tình huống của một nhân viên với một khóa khi được giao (mục 4.3 tài liệu thống nhất nghiệp vụ).</summary>
public static class AssignSituation
{
    /// <summary>T1 — chưa có ghi danh nào: tạo mới.</summary>
    public const string New = "NEW";
    /// <summary>T2 — có ghi danh đang hiệu lực: dùng chung, giữ phiên bản/lớp/hạn.</summary>
    public const string Shared = "SHARED";
    /// <summary>T3 — đã hoàn thành và Đạt (và được công nhận kết quả cũ): không tạo mới.</summary>
    public const string Recognized = "RECOGNIZED";
    /// <summary>T4 — đã Không đạt/hủy/rút (hoặc Đạt nhưng không công nhận kết quả cũ): tạo ghi danh mới (học lại).</summary>
    public const string Retake = "RETAKE";
    /// <summary>Khóa tự chọn Blended chưa chọn lớp: không ghi danh, nhân viên tự đăng ký sau.</summary>
    public const string Skipped = "SKIPPED";

    /// <summary>Tình huống phải tạo ghi danh mới.</summary>
    public static bool CreatesEnrollment(string s) => s is New or Retake;
}

/// <summary>Ghi danh hiện có của nhân viên cho cùng một khóa (mọi phiên bản).</summary>
public record EnrollmentFact(int EnrollmentId, string Status, string? Result, DateTime? CompletedAt, DateOnly? DueDate = null);

public record SituationResult(string Situation, int? EnrollmentId = null);

/// <summary>Quy tắc ghi danh dùng chung BR-15, BR-16 (T1–T4). Hàm thuần, có test đơn vị.</summary>
public static class EnrollmentRules
{
    public static bool IsActive(string status) => status is EnrollmentStatus.NotStarted or EnrollmentStatus.InProgress;

    /// <summary>
    /// Xét các ghi danh hiện có của một nhân viên cho cùng khóa. Thứ tự ưu tiên: đang hiệu lực (T2) → đã Đạt và
    /// được công nhận (T3, lấy lần hoàn thành sớm nhất) → chưa từng ghi danh (T1) → còn lại là học lại (T4).
    /// Giao khóa lẻ luôn công nhận kết quả cũ (<paramref name="acceptPriorResult"/> = true); giao chương trình theo
    /// <c>LearningPathCourses.AcceptPriorResult</c>. Không công nhận thì Đạt cũ được xử lý như T1 — vẫn tạo mới.
    /// </summary>
    public static SituationResult Classify(IReadOnlyCollection<EnrollmentFact> existing, bool acceptPriorResult = true)
    {
        var active = existing.FirstOrDefault(e => IsActive(e.Status));
        if (active is not null) return new(AssignSituation.Shared, active.EnrollmentId);

        var passed = existing
            .Where(e => e.Status == EnrollmentStatus.Completed && e.Result == EnrollmentResults.Passed)
            .OrderBy(e => e.CompletedAt).ThenBy(e => e.EnrollmentId)
            .FirstOrDefault();
        if (passed is not null && acceptPriorResult) return new(AssignSituation.Recognized, passed.EnrollmentId);

        return existing.Count == 0 || (passed is not null && existing.All(e => e.Status == EnrollmentStatus.Completed))
            ? new(AssignSituation.New)
            : new(AssignSituation.Retake);
    }

    /// <summary>
    /// Cảnh báo khi dùng chung ghi danh có hạn muộn hơn (hoặc không có hạn) so với hạn của lượt giao mới (mục 4.5):
    /// hạn ghi danh không tự đổi, QLĐT có thể rút ngắn.
    /// </summary>
    public static bool DueLaterThan(DateOnly? enrollmentDue, DateOnly? assignmentDue) =>
        assignmentDue is not null && (enrollmentDue is null || enrollmentDue > assignmentDue);

    /// <summary>
    /// Hạn của ghi danh mới: hạn giao nếu có; Blended không có hạn giao thì lấy ngày kết thúc lớp.
    /// </summary>
    public static DateOnly? NewDueDate(DateOnly? assignmentDue, DateOnly? classEndDate) => assignmentDue ?? classEndDate;

    /// <summary>Mở đăng ký: còn trong khoảng thời gian mở (thời điểm UTC; <c>until</c> null = không giới hạn).</summary>
    public static bool IsOpenAt(DateTime? from, DateTime? until, DateTime nowUtc) =>
        (from is null || from <= nowUtc) && (until is null || nowUtc < until);

    /// <summary>
    /// Trạng thái suy ra của một đợt giao/mở đăng ký: giao học <c>ACTIVE</c>/<c>CANCELLED</c>; mở đăng ký <c>UPCOMING</c>/<c>OPEN</c>/
    /// <c>CLOSED</c>/<c>CANCELLED</c>. Đợt còn ít nhất một dòng hiệu lực thì chưa coi là đã hủy.
    /// </summary>
    public static string BatchState(string mode, int activeRows, DateTime? from, DateTime? until, DateTime nowUtc) =>
        activeRows == 0 ? "CANCELLED" : mode == AssignmentModes.Assign ? "ACTIVE"
        : IsOpenAt(from, until, nowUtc) ? "OPEN" : from > nowUtc ? "UPCOMING" : "CLOSED";
}

/// <summary>Quy tắc chọn đối tượng giao học.</summary>
public static class OrgRules
{
    /// <summary>
    /// Các phòng ban đã chọn cùng mọi phòng ban con cháu: giao cho "Phòng Triển khai" gồm cả các tổ trực thuộc.
    /// <paramref name="parentOf"/>: DepartmentId → ParentId. An toàn với dữ liệu vòng (đã chặn khi lưu).
    /// </summary>
    public static HashSet<int> WithDescendants(IReadOnlyDictionary<int, int?> parentOf, IEnumerable<int> roots)
    {
        var result = roots.ToHashSet();
        var children = parentOf.Where(p => p.Value is not null).ToLookup(p => p.Value!.Value, p => p.Key);
        var queue = new Queue<int>(result);
        while (queue.Count > 0)
            foreach (var child in children[queue.Dequeue()])
                if (result.Add(child)) queue.Enqueue(child);
        return result;
    }
}
