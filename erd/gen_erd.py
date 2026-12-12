# -*- coding: utf-8 -*-
"""Sinh sơ đồ CSDL BRAVO LMS (27 bảng): file .drawio + ảnh PNG cùng một bố cục.

Chạy:  python gen_erd.py [a4|full]  (tạo BRAVO-LMS-CSDL-27-Bang[-A4].drawio và .png ở thư mục cha)
Bố cục bảng, cổng nối và đường gấp khúc được tính một lần rồi dùng chung cho cả hai đầu ra,
nên ảnh PNG và file draw.io khớp nhau.
"""
import heapq, html, math, os, sys
from PIL import Image, ImageDraw, ImageFont

OUT_DIR = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
# Chế độ: "a4" (mặc định) = khổ dọc A4, mỗi bảng chỉ hiện cột khóa; "full" = đầy đủ cột, khổ ngang
MODE = sys.argv[1] if len(sys.argv) > 1 else "a4"
BASENAME = "BRAVO-LMS-CSDL-27-Bang" + ("-A4" if MODE == "a4" else "")
LINE = "#333333"

# Nhóm chức năng: màu tiêu đề bảng (nhạt, in đen trắng vẫn rõ)
GROUPS = [
    ("Hệ thống và tổ chức", "#DCE6F2",
     ["Departments", "Positions", "Users", "UserRoles", "Notifications", "AuditLogs"]),
    ("Khóa đào tạo và đánh giá", "#E2EFDA",
     ["Categories", "Courses", "CourseVersions", "Modules", "LearningActivities", "Questions", "InstructorAssignments"]),
    ("Kho tài liệu", "#FFF2CC", ["Documents", "DocumentVersions", "DocumentAccess"]),
    ("Tổ chức đào tạo", "#FCE4D6",
     ["LearningPaths", "LearningPathCourses", "TrainingAssignments", "Classes", "ClassSessions", "Enrollments"]),
    ("Học tập", "#E4DFEC", ["ActivityProgress", "QuizAttempts", "AssignmentSubmissions", "Attendances"]),
    ("Diễn đàn", "#EDEDED", ["ForumPosts"]),
]
GROUP_COLOR = {n: c for _, c, names in GROUPS for n in names}

FONT_DIR = "C:/Windows/Fonts/"
FS = 11
HEADER_H, ROW_H, G = 24, 16, 16
COL_GAP, ROW_GAP = 144, 48
SCALE = 2


def font(bold=False, size=FS, scale=1):
    return ImageFont.truetype(FONT_DIR + ("arialbd.ttf" if bold else "arial.ttf"), int(round(size * scale)))


F1, FB1 = font(), font(True)

# --------------------------------------------------------------------------------------------
# 1. Định nghĩa bảng: "Khóa Tên Kiểu [N]"  ("-" = không có khóa, "N" = cho phép NULL)
# --------------------------------------------------------------------------------------------
SPEC = """
Departments
PK DepartmentId int
U1 Code varchar(20)
- Name nvarchar(200)
FK1 ParentId int N
- IsActive bit

Positions
PK PositionId int
U1 Code varchar(20)
- Name nvarchar(150)
- IsActive bit

Users
PK UserId int
U1 EmployeeCode varchar(20)
U2 Username varchar(50)
- PasswordHash varchar(255)
- FullName nvarchar(150)
U3 Email varchar(150)
FK1 DepartmentId int
FK2 PositionId int N
- HireDate date N
- Status varchar(20)
- FailedLoginCount int
- LockoutUntil datetime2 N
- PasswordChangedAt datetime2 N
- LastLoginAt datetime2 N

UserRoles
PK,FK1 UserId int
PK RoleCode varchar(10)
FK2 GrantedBy int N
- GrantedAt datetime2

Notifications
PK NotificationId bigint
FK1 UserId int
- Type varchar(30)
- Title nvarchar(200)
- Content nvarchar(1000) N
- RefType varchar(30) N
- RefId int N
- IsRead bit
- ReadAt datetime2 N
- CreatedAt datetime2

AuditLogs
PK AuditLogId bigint
FK1 UserId int N
- Action varchar(50)
- EntityType varchar(50)
- EntityId bigint N
- Note nvarchar(1000) N
- DataJson nvarchar(max) N
- IpAddress varchar(45) N
- CreatedAt datetime2

Categories
PK CategoryId int
U1 CategoryType varchar(10)
FK1,U1 ParentId int N
U1 Name nvarchar(200)
- IsActive bit

Courses
PK CourseId int
U1 Code varchar(30)
- Name nvarchar(250)
FK1 CategoryId int
- DeliveryMode varchar(20)
- Description nvarchar(max) N
- Objectives nvarchar(max) N
- TargetAudience nvarchar(500) N
- ThumbnailPath varchar(500) N
- Status varchar(20)
- ForumEnabled bit
- ForumReadOnly bit

CourseVersions
PK CourseVersionId int
FK1,U1 CourseId int
U1 VersionNo int
- EstimatedHours decimal(5,1) N
- DefaultCompletionDays int N
- ChangeNote nvarchar(1000) N
- Status varchar(20)
- ReviewNote nvarchar(1000) N
- PublishedAt datetime2 N

Modules
PK ModuleId int
FK1 CourseVersionId int
- Title nvarchar(250)
- SortOrder int

LearningActivities
PK ActivityId int
FK1 ModuleId int
FK1,FK2 CourseVersionId int
- Title nvarchar(250)
- Description nvarchar(max) N
- ActivityType varchar(20)
- IsRequired bit
- SortOrder int
- EstimatedMinutes int N
FK2 PrerequisiteActivityId int N
- ContentPath varchar(500) N
FK3 DocumentVersionId int N
- VideoDurationSec int N
- MinWatchPercent tinyint N
- RequireReadConfirm bit
- TimeLimitMinutes int N
- MaxAttempts int N
- Instructions nvarchar(max) N
- DueOffsetDays int N
- AllowResubmit bit
- PassScore decimal(5,2) N
- RequireAttendance bit

Questions
PK QuestionId int
FK1 ActivityId int
- QuestionType varchar(20)
- Content nvarchar(max)
- OptionsJson nvarchar(max)
- SortOrder int

InstructorAssignments
PK InstructorAssignmentId int
FK1 UserId int
FK2 CourseId int N
FK3 ClassId int N
- IsPrimary bit
FK4 AssignedBy int
- AssignedAt datetime2

Documents
PK DocumentId int
FK1 CategoryId int
- Title nvarchar(300)
- Description nvarchar(max) N
- Keywords nvarchar(500) N
- Visibility varchar(20)
- Status varchar(20)
FK2 CurrentVersionId int N

DocumentVersions
PK DocumentVersionId int
FK1,U1 DocumentId int
U1 VersionNo int
- FilePath varchar(500)
- FileName nvarchar(255)
- MimeType varchar(100)
- FileSizeBytes bigint
- ChangeNote nvarchar(1000) N
- Status varchar(20)
- ReviewNote nvarchar(1000) N
FK2 UploadedBy int
- UploadedAt datetime2

DocumentAccess
PK DocumentAccessId int
FK1,U1 DocumentId int
FK2,U1 DepartmentId int N
U1 RoleCode varchar(10) N

LearningPaths
PK LearningPathId int
U1 Code varchar(30)
- Name nvarchar(250)
- Description nvarchar(max) N
- DefaultDurationDays int N
- Status varchar(20)

LearningPathCourses
PK,FK1,FK3 LearningPathId int
PK,FK2 CourseId int
- SortOrder int
- IsRequired bit
FK3 PrerequisiteCourseId int N
- AcceptPriorResult bit

TrainingAssignments
PK TrainingAssignmentId int
- BatchId uniqueidentifier
- Mode varchar(10)
FK1 CourseVersionId int N
FK2 ClassId int N
FK3 LearningPathId int N
- TargetType varchar(20)
- TargetId int N
- TargetLabel nvarchar(200) N
- DueDate date N
- OpenFrom datetime2 N
- OpenUntil datetime2 N
- Status varchar(20)

Classes
PK ClassId int
FK1 CourseVersionId int
FK1 CourseId int
U1 Code varchar(30)
- Name nvarchar(250)
- StartDate date
- EndDate date
- Capacity int N
- EnrolledCount int
- Status varchar(20)
- ForumEnabled bit
- ForumReadOnly bit

ClassSessions
PK SessionId int
FK1 ClassId int
FK1,FK2 CourseVersionId int
FK2 ActivityId int
FK3 InstructorId int
- StartTime datetime2
- EndTime datetime2
- Location nvarchar(300) N
- MeetingUrl varchar(500) N
- Preparation nvarchar(1000) N
- Status varchar(20)

Enrollments
PK EnrollmentId int
FK1 UserId int
FK2 CourseId int
FK2,FK3 CourseVersionId int
FK3 ClassId int N
FK4 TrainingAssignmentId int N
- Source varchar(10)
- EnrolledAt datetime2
- StartedAt datetime2 N
- DueDate date N
- Status varchar(20)
- ProgressPercent decimal(5,2)
- CompletedAt datetime2 N
- Result varchar(10) N
- FinalScore decimal(5,2) N
FK5 FinalizedBy int N
- FinalizedAt datetime2 N

ActivityProgress
PK,FK1 EnrollmentId int
PK,FK2 ActivityId int
FK1,FK2 CourseVersionId int
- Status varchar(20)
- WatchedSeconds int N
- LastPositionSec int N
- ReadConfirmedAt datetime2 N
- BestScore decimal(5,2) N
- LastAccessAt datetime2 N
- CompletedAt datetime2 N

QuizAttempts
PK QuizAttemptId bigint
FK1,U1 EnrollmentId int
FK2,U1 ActivityId int
FK1,FK2 CourseVersionId int
U1 AttemptNo int
- StartedAt datetime2
- SubmittedAt datetime2 N
- AnswersJson nvarchar(max) N
- Score decimal(5,2) N
- Status varchar(20)

AssignmentSubmissions
PK SubmissionId int
FK1,U1 EnrollmentId int
FK2,U1 ActivityId int
FK1,FK2 CourseVersionId int
U1 SubmissionNo int
- FilePath varchar(500)
- FileName nvarchar(255)
- SubmittedAt datetime2
- Status varchar(20)
- Score decimal(5,2) N
- Feedback nvarchar(2000) N
FK3 GradedBy int N
- GradedAt datetime2 N

Attendances
PK,FK1 SessionId int
PK,FK2 EnrollmentId int
FK1,FK2 ClassId int
- Status varchar(20)
- Note nvarchar(500) N
FK3 RecordedBy int
- RecordedAt datetime2

ForumPosts
PK PostId int
FK1 CourseId int
FK2 ClassId int N
FK3 ParentPostId int N
- Title nvarchar(250) N
- Content nvarchar(max)
- AttachmentPath varchar(500) N
- AttachmentName nvarchar(255) N
- IsPinned bit
- IsHidden bit
FK4 AcceptedReplyId int N
"""

# Quan hệ được vẽ: (bảng con, cột FK, bảng cha). Các cột người thao tác (...By) không vẽ đường.
EDGES = [
    ("Users", "DepartmentId", "Departments"),
    ("Users", "PositionId", "Positions"),
    ("UserRoles", "UserId", "Users"),
    ("Notifications", "UserId", "Users"),
    ("AuditLogs", "UserId", "Users"),
    ("Courses", "CategoryId", "Categories"),
    ("Documents", "CategoryId", "Categories"),
    ("CourseVersions", "CourseId", "Courses"),
    ("Modules", "CourseVersionId", "CourseVersions"),
    ("LearningActivities", "ModuleId", "Modules"),
    ("LearningActivities", "DocumentVersionId", "DocumentVersions"),
    ("Questions", "ActivityId", "LearningActivities"),
    ("InstructorAssignments", "UserId", "Users"),
    ("InstructorAssignments", "CourseId", "Courses"),
    ("InstructorAssignments", "ClassId", "Classes"),
    ("DocumentVersions", "DocumentId", "Documents"),
    ("Documents", "CurrentVersionId", "DocumentVersions"),
    ("DocumentAccess", "DocumentId", "Documents"),
    ("DocumentAccess", "DepartmentId", "Departments"),
    ("LearningPathCourses", "LearningPathId", "LearningPaths"),
    ("LearningPathCourses", "CourseId", "Courses"),
    ("TrainingAssignments", "CourseVersionId", "CourseVersions"),
    ("TrainingAssignments", "ClassId", "Classes"),
    ("TrainingAssignments", "LearningPathId", "LearningPaths"),
    ("Classes", "CourseVersionId", "CourseVersions"),
    ("ClassSessions", "ClassId", "Classes"),
    ("ClassSessions", "ActivityId", "LearningActivities"),
    ("ClassSessions", "InstructorId", "Users"),
    ("Enrollments", "UserId", "Users"),
    ("Enrollments", "CourseVersionId", "CourseVersions"),
    ("Enrollments", "ClassId", "Classes"),
    ("Enrollments", "TrainingAssignmentId", "TrainingAssignments"),
    ("ActivityProgress", "EnrollmentId", "Enrollments"),
    ("ActivityProgress", "ActivityId", "LearningActivities"),
    ("QuizAttempts", "EnrollmentId", "Enrollments"),
    ("QuizAttempts", "ActivityId", "LearningActivities"),
    ("AssignmentSubmissions", "EnrollmentId", "Enrollments"),
    ("AssignmentSubmissions", "ActivityId", "LearningActivities"),
    ("Attendances", "SessionId", "ClassSessions"),
    ("Attendances", "EnrollmentId", "Enrollments"),
    ("ForumPosts", "CourseId", "Courses"),
    ("ForumPosts", "ClassId", "Classes"),
]
# Quan hệ tự tham chiếu: (bảng, cột FK)
SELF = [
    ("Departments", "ParentId"),
    ("Categories", "ParentId"),
    ("LearningActivities", "PrerequisiteActivityId"),
    ("LearningPathCourses", "PrerequisiteCourseId"),
    ("ForumPosts", "ParentPostId"),
    ("ForumPosts", "AcceptedReplyId"),
]

# Bố cục theo cột (trái → phải), mỗi cột xếp bảng từ trên xuống
LAYOUT = [
    ["UserRoles", "Positions", "Departments", "AuditLogs"],
    ["Notifications", "Users"],
    ["Categories", "Documents", "DocumentAccess", "DocumentVersions"],
    ["Courses", "CourseVersions", "Modules", "Questions"],
    ["LearningActivities", "LearningPaths", "LearningPathCourses"],
    ["InstructorAssignments", "Classes", "ClassSessions", "ForumPosts"],
    ["TrainingAssignments", "Enrollments"],
    ["ActivityProgress", "QuizAttempts", "AssignmentSubmissions", "Attendances"],
]


# --------------------------------------------------------------------------------------------
# 2. Đọc đặc tả, đo kích thước bảng
# --------------------------------------------------------------------------------------------
def parse(spec):
    tables = {}
    for block in spec.strip().split("\n\n"):
        lines = [l.strip() for l in block.strip().splitlines() if l.strip()]
        name, rows = lines[0], []
        for l in lines[1:]:
            parts = l.split()
            key = "" if parts[0] == "-" else parts[0]
            null = len(parts) > 3 and parts[3] == "N"
            rows.append({"key": key, "name": parts[1], "type": parts[2], "null": null,
                         "pk": key.startswith("PK")})
        tables[name] = {"name": name, "rows": rows}
    return tables


T = parse(SPEC)
assert len(T) == 27, len(T)
assert set(GROUP_COLOR) == set(T), set(T) ^ set(GROUP_COLOR)

# Chế độ A4: chỉ giữ cột khóa (PK/FK/U), các cột còn lại gộp thành dòng "+ n cột khác"
for t in T.values():
    t["more"] = 0
    if MODE == "a4":
        keep = [r for r in t["rows"] if r["key"]]
        t["more"] = len(t["rows"]) - len(keep)
        t["rows"] = keep
        for r in t["rows"]:
            r["null"] = False
SHOW_NULL = MODE != "a4"


def more_text(t):
    return f"+ {t['more']} cột khác" if t["more"] else ""


def tw(text, bold=False):
    return (FB1 if bold else F1).getlength(text)


def ceil_to(v, m):
    return int(math.ceil(v / m) * m)


for t in T.values():
    rows = t["rows"]
    t["kw"] = max(40, ceil_to(max(tw(r["key"]) for r in rows) + 10, 2))
    t["nw"] = ceil_to(max(tw(r["name"], r["pk"]) for r in rows) + 14, 2)
    t["tyw"] = ceil_to(max(tw(r["type"]) for r in rows) + 12, 2)
    t["nullw"] = 34 if any(r["null"] for r in rows) else 6
    w = t["kw"] + t["nw"] + t["tyw"] + t["nullw"]
    w = max(w, tw(t["name"], True) + 24, t["kw"] + tw(more_text(t)) + 16)
    t["w"] = ceil_to(w, G)
    t["nullw"] += t["w"] - (t["kw"] + t["nw"] + t["tyw"] + t["nullw"])
    t["h"] = HEADER_H + ROW_H * (len(rows) + (1 if t["more"] else 0))
    t["npk"] = sum(1 for r in rows if r["pk"])

# Bố cục khổ dọc A4: lưới 4 cột, đọc từ trên xuống theo nhóm nghiệp vụ (None = ô trống)
GRID_A4 = [
    ["Notifications", "UserRoles", "AuditLogs", None],
    [None, "Users", "Departments", "Positions"],
    ["Categories", "Documents", "DocumentVersions", "DocumentAccess"],
    ["InstructorAssignments", "Courses", "CourseVersions", "Modules"],
    ["LearningPaths", "LearningPathCourses", "Classes", "LearningActivities"],
    ["ForumPosts", "TrainingAssignments", "ClassSessions", "Questions"],
    [None, "Enrollments", "Attendances", "ActivityProgress"],
    [None, None, "AssignmentSubmissions", "QuizAttempts"],
]
LEGEND = None
REGIONS = []
# Bố cục bản đầy đủ: 2 hàng vùng; mỗi vùng gồm các cột bảng (trái → phải, trên → dưới)
REGION_LAYOUT = [
    [("Hệ thống và tổ chức", [["Notifications", "AuditLogs"], ["UserRoles", "Users"], ["Departments", "Positions"]]),
     ("Kho tài liệu", [["Documents", "DocumentVersions", "DocumentAccess"]]),
     ("Khóa đào tạo và đánh giá", [["Categories", "Courses", "InstructorAssignments"], ["CourseVersions", "Modules"],
                               ["LearningActivities", "Questions"]])],
    [("Diễn đàn", [["ForumPosts"]]),
     ("Tổ chức đào tạo", [["LearningPaths", "LearningPathCourses"], ["Classes", "ClassSessions"],
                          ["TrainingAssignments", "Enrollments"]]),
     ("Học tập", [["Attendances", "AssignmentSubmissions"], ["ActivityProgress", "QuizAttempts"]])],
]

# Đặt vị trí
if MODE == "a4":
    COL_GAP, ROW_GAP = 128, 96
    ncol = len(GRID_A4[0])
    colw = [max(T[r[c]]["w"] for r in GRID_A4 if r[c]) for c in range(ncol)]
    colx, x = [], 64
    for c in range(ncol):
        colx.append(x)
        x = ceil_to(x + colw[c] + COL_GAP, G)
    y = 64
    rowy = []
    for row in GRID_A4:
        rowy.append(y)
        for c, n in enumerate(row):
            if n:
                t = T[n]
                t["x"] = colx[c] + (colw[c] - t["w"]) // 2 // G * G
                t["y"] = y
        y = ceil_to(y + max(T[n]["h"] for n in row if n) + ROW_GAP, G)
    # Chú giải đặt ở ô trống cuối lưới
    LEGEND = {"x": colx[0], "y": rowy[-1], "w": ceil_to(colw[0] + COL_GAP + colw[1], G), "h": 0}
    LEGEND["h"] = ceil_to(30 + 18 * len(GROUPS) + 12 + 18 * 3, G)
else:
    # Bản đầy đủ: bảng xếp trong các vùng nhóm nghiệp vụ, vùng được tô màu nền
    IN_CG, IN_RG, PAD, LABEL_H, REG_GAP = 112, 72, 40, 32, 112
    regs_rows = []
    for row in REGION_LAYOUT:
        rr = []
        for gname, cols in row:
            colw = [max(T[n]["w"] for n in c) for c in cols]
            colh = [sum(T[n]["h"] for n in c) + IN_RG * (len(c) - 1) for c in cols]
            w = ceil_to(2 * PAD + sum(colw) + IN_CG * (len(cols) - 1), G)
            h = ceil_to(LABEL_H + 2 * PAD + max(colh), G)
            rr.append({"name": gname, "cols": cols, "colw": colw, "w": w, "h": h})
        regs_rows.append(rr)
    roww = [sum(g["w"] for g in rr) + REG_GAP * (len(rr) - 1) for rr in regs_rows]
    y = 48
    for rr, rw in zip(regs_rows, roww):
        extra = (max(roww) - rw) // len(rr) // G * G
        rh = max(g["h"] for g in rr)
        x = 48
        for g in rr:
            g["x"], g["y"], g["h"] = x, y, rh
            g["w"] += extra
            cx = x + PAD + extra // 2 // G * G
            for c, cw in zip(g["cols"], g["colw"]):
                ty = y + LABEL_H + PAD
                for n in c:
                    t = T[n]
                    t["x"] = cx + (cw - t["w"]) // 2 // G * G
                    t["y"] = ty
                    ty = ceil_to(ty + t["h"] + IN_RG, G)
                cx = ceil_to(cx + cw + IN_CG, G)
            g["color"] = dict((n, c) for n, c, _ in GROUPS)[g["name"]]
            REGIONS.append(g)
            x = ceil_to(x + g["w"] + REG_GAP, G)
        y = ceil_to(y + rh + REG_GAP, G)
assert all("x" in t for t in T.values()), [n for n, t in T.items() if "x" not in t]
LEGEND_NOTES = [
    "Bảng chỉ hiển thị cột khóa (PK, FK, U); cột đầy đủ xem bảng đặc tả CSDL.",
    "Cột người thao tác (...By) tham chiếu Users, không vẽ đường nối.",
    "Mọi bảng nghiệp vụ có thêm CreatedAt, CreatedBy, UpdatedAt, UpdatedBy.",
]


def row_index(t, col):
    for i, r in enumerate(t["rows"]):
        if r["name"] == col:
            return i
    raise KeyError((t["name"], col))


def row_y(t, i):
    return t["y"] + HEADER_H + ROW_H * i + ROW_H // 2


# --------------------------------------------------------------------------------------------
# 3. Định tuyến đường gấp khúc (A* trên lưới G px)
# --------------------------------------------------------------------------------------------
X0, Y0 = 0, 0
BOXES = list(T.values()) + ([LEGEND] if LEGEND else [])
XMAX = max(t["x"] + t["w"] for t in BOXES + REGIONS) + (48 if REGIONS else 96)
YMAX = max(t["y"] + t["h"] for t in BOXES + REGIONS) + (48 if REGIONS else 96)
NX, NY = XMAX // G + 1, YMAX // G + 1
INFL = 6
blocked = [[False] * NY for _ in range(NX)]
for t in BOXES:
    for i in range(max(0, (t["x"] - INFL) // G), min(NX, (t["x"] + t["w"] + INFL) // G + 1)):
        for j in range(max(0, (t["y"] - INFL) // G), min(NY, (t["y"] + t["h"] + INFL) // G + 1)):
            px, py = i * G, j * G
            if t["x"] - INFL <= px <= t["x"] + t["w"] + INFL and t["y"] - INFL <= py <= t["y"] + t["h"] + INFL:
                blocked[i][j] = True

seg_used = {}    # ((i,j),(i2,j2)) -> count
node_dirs = {}   # (i,j) -> set('h','v')
DIRS = [(1, 0), (-1, 0), (0, 1), (0, -1)]
BEND, SEG_REUSE, CROSS, TURN_ON_USED = 48, 400, 10, 60


def seg_key(a, b):
    return (a, b) if a <= b else (b, a)


def astar(start, sdir, goal, gdir, box):
    (x0, y0, x1, y1) = box
    sx, sy = start
    gx, gy = goal
    h0 = (abs(sx - gx) + abs(sy - gy)) * G
    openq = [(h0, 0, sx, sy, sdir)]
    best = {(sx, sy, sdir): 0}
    prev = {}
    while openq:
        f, g, cx, cy, d = heapq.heappop(openq)
        if (cx, cy) == (gx, gy) and d == gdir:
            path = [(cx, cy, d)]
            k = (cx, cy, d)
            while k in prev:
                k = prev[k]
                path.append(k)
            return g, [(p[0], p[1]) for p in reversed(path)]
        if best.get((cx, cy, d), 1e18) < g:
            continue
        for nd, (dx, dy) in enumerate(DIRS):
            if (DIRS[d][0] + dx, DIRS[d][1] + dy) == (0, 0):
                continue
            nx, ny = cx + dx, cy + dy
            if not (x0 <= nx <= x1 and y0 <= ny <= y1):
                continue
            if blocked[nx][ny] and (nx, ny) != (gx, gy):
                continue
            cost = G
            orient = "h" if dy == 0 else "v"
            if nd != d:
                cost += BEND
                if (cx, cy) in node_dirs:
                    cost += TURN_ON_USED
            if seg_key((cx, cy), (nx, ny)) in seg_used:
                cost += SEG_REUSE
            nd_set = node_dirs.get((nx, ny))
            if nd_set:
                cost += CROSS if orient not in nd_set else SEG_REUSE // 4
            ng = g + cost
            key = (nx, ny, nd)
            if ng < best.get(key, 1e18):
                best[key] = ng
                prev[key] = (cx, cy, d)
                heapq.heappush(openq, (ng + (abs(nx - gx) + abs(ny - gy)) * G, ng, nx, ny, nd))
    return None


def register(nodes):
    for a, b in zip(nodes, nodes[1:]):
        seg_used[seg_key(a, b)] = seg_used.get(seg_key(a, b), 0) + 1
        o = "h" if a[1] == b[1] else "v"
        node_dirs.setdefault(a, set()).add(o)
        node_dirs.setdefault(b, set()).add(o)


slots = {}  # (table, side) -> set(y đã dùng)


def port(t, side, py):
    px = t["x"] + t["w"] if side == "R" else t["x"]
    stub = (px + 2 * G) // G if side == "R" else (px - 2 * G) // G  # đủ chỗ cho nhãn bản số
    return (px, py), (stub, py // G)


def pick_slot(t, side, want_y):
    """Vị trí cắm đầu bảng cha: mọi mốc lưới dọc theo cạnh, ưu tiên các dòng cột khóa chính."""
    used = slots.get((t["name"], side), set())
    pk_ys = {row_y(t, i) for i in range(t["npk"] or 1)}
    cands = [y for y in range(t["y"] + G, t["y"] + t["h"], G) if y not in used]
    return min(cands, key=lambda y: (y not in pk_ys, abs(y - want_y), y))


def simplify(points):
    out = [points[0]]
    for p in points[1:]:
        if len(out) >= 2 and (out[-2][0] == out[-1][0] == p[0] or out[-2][1] == out[-1][1] == p[1]):
            out[-1] = p
        elif p != out[-1]:
            out.append(p)
    return out


routes = []   # dict(points=[(x,y)...], src, dst, src_side, dst_side, src_label, dst_label)

# 3a. Quan hệ tự tham chiếu: vòng bên phải bảng
loop_count = {}
for tname, col in SELF:
    t = T[tname]
    i_fk = row_index(t, col)
    k = loop_count.get(tname, 0) + 1
    loop_count[tname] = k
    y1 = row_y(t, i_fk)
    y2 = row_y(t, 0) if k == 1 else pick_slot(t, "R", row_y(t, 0))
    slots.setdefault((tname, "R"), set()).update({y1, y2})
    xr = t["x"] + t["w"]
    lx = xr + G * (k + 2)  # chừa chỗ cho nhãn bản số và cột cắm của đường khác
    pts = [(xr, y1), (lx, y1), (lx, y2), (xr, y2)]
    register([(lx // G, y1 // G), (lx // G, y2 // G)] if y1 != y2 else [(lx // G, y1 // G)])
    null = t["rows"][i_fk]["null"]
    routes.append(dict(points=pts, src=tname, dst=tname, src_side="R", dst_side="R",
                       src_label="0..*", dst_label="0..1" if null else "1"))

# 3b. Quan hệ giữa hai bảng
def edge_len(e):
    c, _, p = e
    return abs(T[c]["x"] - T[p]["x"]) + abs(T[c]["y"] - T[p]["y"])


for child, col, parent in sorted(EDGES, key=edge_len):
    c, p = T[child], T[parent]
    i_fk = row_index(c, col)
    null = c["rows"][i_fk]["null"]
    best = None
    for cs in ("R", "L"):
        if row_y(c, i_fk) in slots.get((child, cs), set()):
            continue
        cport, cstub = port(c, cs, row_y(c, i_fk))
        for ps in ("R", "L"):
            i_pk = pick_slot(p, ps, cport[1])
            pport, pstub = port(p, ps, i_pk)
            pad = 18
            box = (max(0, min(cstub[0], pstub[0]) - pad), max(0, min(cstub[1], pstub[1]) - pad),
                   min(NX - 1, max(cstub[0], pstub[0]) + pad), min(NY - 1, max(cstub[1], pstub[1]) + pad))
            sdir = 0 if cs == "R" else 1
            gdir = 1 if ps == "R" else 0
            res = astar(cstub, sdir, pstub, gdir, box)
            if res is None:
                res = astar(cstub, sdir, pstub, gdir, (0, 0, NX - 1, NY - 1))
            if res is None:
                continue
            cost, nodes = res
            if best is None or cost < best[0]:
                best = (cost, nodes, cs, ps, i_pk, cport, pport)
    if best is None:
        print("FAIL", child, col, parent, file=sys.stderr); continue
        sys.exit("Không định tuyến được %s.%s -> %s" % (child, col, parent))
    cost, nodes, cs, ps, i_pk, cport, pport = best
    slots.setdefault((child, cs), set()).add(row_y(c, i_fk))
    slots.setdefault((parent, ps), set()).add(i_pk)
    register(nodes)
    pts = simplify([cport] + [(nx * G, ny * G) for nx, ny in nodes] + [pport])
    routes.append(dict(points=pts, src=child, dst=parent, src_side=cs, dst_side=ps,
                       src_label="0..*", dst_label="0..1" if null else "1"))


# --------------------------------------------------------------------------------------------
# 4. Xuất PNG
# --------------------------------------------------------------------------------------------
def header_fill(t):
    return GROUP_COLOR[t["name"]] if MODE == "a4" else "#F2F2F2"


def lighten(c, k):
    c = c.lstrip("#")
    return "#" + "".join("%02X" % int(255 - (255 - int(c[i:i + 2], 16)) * k) for i in (0, 2, 4))


def darken(c, k):
    c = c.lstrip("#")
    return "#" + "".join("%02X" % int(int(c[i:i + 2], 16) * k) for i in (0, 2, 4))


def render_png(path):
    S = SCALE
    W, H = XMAX * S, YMAX * S
    img = Image.new("RGB", (W, H), "white")
    d = ImageDraw.Draw(img)
    f, fb, fs = font(scale=S), font(True, scale=S), font(size=10, scale=S)
    fi = ImageFont.truetype(FONT_DIR + "ariali.ttf", int(round(10 * S)))
    lw = max(1, int(round(1.1 * S)))
    fr = font(True, size=14, scale=S)
    for g in REGIONS:
        x, y, w, h = g["x"] * S, g["y"] * S, g["w"] * S, g["h"] * S
        d.rounded_rectangle([x, y, x + w, y + h], radius=10 * S, fill=lighten(g["color"], 0.75),
                            outline=darken(g["color"], 0.7), width=lw)
        d.text((x + 16 * S, y + 22 * S), g["name"].upper(), font=fr, fill=darken(g["color"], 0.35), anchor="lm")
    for r in routes:
        pts = [(x * S, y * S) for x, y in r["points"]]
        d.line(pts, fill=LINE, width=lw, joint="curve")
        for (px, py), side, lab in ((r["points"][0], r["src_side"], r["src_label"]),
                                    (r["points"][-1], r["dst_side"], r["dst_label"])):
            if side == "R":
                d.text(((px + 3) * S, (py - 2) * S), lab, font=fs, fill=LINE, anchor="ls")
            else:
                d.text(((px - 3) * S, (py - 2) * S), lab, font=fs, fill=LINE, anchor="rs")
    for t in T.values():
        x, y, w, h = t["x"] * S, t["y"] * S, t["w"] * S, t["h"] * S
        d.rectangle([x, y, x + w, y + h], fill="white", outline=LINE, width=lw)
        d.rectangle([x, y, x + w, y + HEADER_H * S], fill=header_fill(t), outline=LINE, width=lw)
        d.text((x + w / 2, y + HEADER_H * S / 2), t["name"], font=fb, fill="black", anchor="mm")
        kx = x + t["kw"] * S
        d.line([(kx, y + HEADER_H * S), (kx, y + h)], fill=LINE, width=lw)
        nx_ = kx + t["nw"] * S
        tx = nx_ + t["tyw"] * S
        for i, r in enumerate(t["rows"]):
            cy = (row_y(t, i)) * S
            d.text((x + 4 * S, cy), r["key"], font=f, fill="black", anchor="lm")
            ff = fb if r["pk"] else f
            d.text((kx + 5 * S, cy), r["name"], font=ff, fill="black", anchor="lm")
            if r["pk"]:
                ln = ff.getlength(r["name"])
                d.line([(kx + 5 * S, cy + 6 * S), (kx + 5 * S + ln, cy + 6 * S)], fill="black", width=max(1, S // 2))
            d.text((nx_ + 4 * S, cy), r["type"], font=f, fill="black", anchor="lm")
            if SHOW_NULL and r["null"]:
                d.text((tx + 2 * S, cy), "NULL", font=fs, fill="black", anchor="lm")
        if t["npk"] and t["npk"] < len(t["rows"]) + (1 if t["more"] else 0):
            yy = y + (HEADER_H + ROW_H * t["npk"]) * S
            d.line([(x, yy), (x + w, yy)], fill=LINE, width=lw)
        if t["more"]:
            cy = row_y(t, len(t["rows"])) * S
            d.text((kx + 5 * S, cy), more_text(t), font=fi, fill="#666666", anchor="lm")
    if LEGEND:
        L = LEGEND
        lx, ly = L["x"] * S, L["y"] * S
        d.rectangle([lx, ly, lx + L["w"] * S, ly + L["h"] * S], fill="white", outline=LINE, width=lw)
        d.text((lx + 10 * S, ly + 16 * S), "Chú giải", font=fb, fill="black", anchor="lm")
        yy = ly + 34 * S
        for name, color, _ in GROUPS:
            d.rectangle([lx + 10 * S, yy - 6 * S, lx + 32 * S, yy + 6 * S], fill=color, outline=LINE, width=lw)
            d.text((lx + 40 * S, yy), name, font=f, fill="black", anchor="lm")
            yy += 18 * S
        yy += 8 * S
        for note in LEGEND_NOTES:
            d.text((lx + 10 * S, yy), "• " + note, font=fs, fill="black", anchor="lm")
            yy += 18 * S
    img.save(path, dpi=(300, 300))


# --------------------------------------------------------------------------------------------
# 5. Xuất draw.io
# --------------------------------------------------------------------------------------------
def table_html(t):
    nul = t["nullw"] if SHOW_NULL else 0
    tyw = t["tyw"] + (0 if SHOW_NULL else t["nullw"])
    cols = (f'<colgroup><col style="width:{t["kw"]}px"><col style="width:{t["nw"]}px">'
            f'<col style="width:{tyw}px">' + (f'<col style="width:{nul}px">' if SHOW_NULL else "") + '</colgroup>')
    ncol = 4 if SHOW_NULL else 3
    out = [f'<table style="width:{t["w"]}px;border-collapse:collapse;table-layout:fixed;'
           f'font-family:Arial;font-size:11px;line-height:15px;" cellpadding="0" cellspacing="0">{cols}'
           f'<tr style="height:{HEADER_H}px;background:{header_fill(t)};"><td colspan="{ncol}" '
           f'style="text-align:center;font-weight:bold;border-bottom:1px solid {LINE};">{t["name"]}</td></tr>']
    for i, r in enumerate(t["rows"]):
        bb = f"border-bottom:1px solid {LINE};" if t["npk"] and i == t["npk"] - 1 and (i < len(t["rows"]) - 1 or t["more"]) else ""
        nm = f'<b><u>{r["name"]}</u></b>' if r["pk"] else r["name"]
        cells = (f'<td style="padding-left:4px;border-right:1px solid {LINE};{bb}">{r["key"]}</td>'
                 f'<td style="padding-left:5px;{bb}">{nm}</td>'
                 f'<td style="padding-left:4px;{bb}">{r["type"]}</td>')
        if SHOW_NULL:
            cells += f'<td style="font-size:10px;padding-left:2px;{bb}">{"NULL" if r["null"] else ""}</td>'
        out.append(f'<tr style="height:{ROW_H}px">{cells}</tr>')
    if t["more"]:
        out.append(f'<tr style="height:{ROW_H}px"><td style="border-right:1px solid {LINE};"></td>'
                   f'<td colspan="{ncol - 1}" style="padding-left:5px;font-style:italic;font-size:10px;color:#666666;">'
                   f'{more_text(t)}</td></tr>')
    out.append("</table>")
    return "".join(out)


def esc(s):
    return html.escape(s, quote=True)


def render_drawio(path):
    cells = ['<mxCell id="0"/>', '<mxCell id="1" parent="0"/>']
    for k, g in enumerate(REGIONS):
        cells.append(f'<mxCell id="r{k}" value="{esc(g["name"].upper())}" style="rounded=1;arcSize=2;absoluteArcSize=1;html=1;'
                     f'whiteSpace=wrap;fillColor={lighten(g["color"], 0.75)};strokeColor={darken(g["color"], 0.7)};'
                     f'fontFamily=Arial;fontSize=14;fontStyle=1;fontColor={darken(g["color"], 0.35)};align=left;'
                     f'verticalAlign=top;spacingLeft=16;spacingTop=8;connectable=0;" vertex="1" parent="1">'
                     f'<mxGeometry x="{g["x"]}" y="{g["y"]}" width="{g["w"]}" height="{g["h"]}" as="geometry"/></mxCell>')
    for n, t in T.items():
        style = ("shape=rectangle;html=1;whiteSpace=wrap;overflow=fill;verticalAlign=top;align=left;"
                 f"spacing=0;fillColor=#FFFFFF;strokeColor={LINE};fontFamily=Arial;fontSize=11;")
        cells.append(f'<mxCell id="t_{n}" value="{esc(table_html(t))}" style="{style}" vertex="1" parent="1">'
                     f'<mxGeometry x="{t["x"]}" y="{t["y"]}" width="{t["w"]}" height="{t["h"]}" as="geometry"/></mxCell>')
    lab_id = 0
    for k, r in enumerate(routes):
        s, dt = T[r["src"]], T[r["dst"]]
        (sx, sy), (ex, ey) = r["points"][0], r["points"][-1]
        style = (f"edgeStyle=none;rounded=0;html=1;endArrow=none;startArrow=none;strokeColor={LINE};"
                 f"exitX={1 if r['src_side'] == 'R' else 0};exitY={(sy - s['y']) / s['h']:.5f};exitDx=0;exitDy=0;exitPerimeter=0;"
                 f"entryX={1 if r['dst_side'] == 'R' else 0};entryY={(ey - dt['y']) / dt['h']:.5f};entryDx=0;entryDy=0;entryPerimeter=0;")
        pts = "".join(f'<mxPoint x="{x}" y="{y}"/>' for x, y in r["points"][1:-1])
        cells.append(f'<mxCell id="e{k}" style="{style}" edge="1" parent="1" source="t_{r["src"]}" target="t_{r["dst"]}">'
                     f'<mxGeometry relative="1" as="geometry"><Array as="points">{pts}</Array></mxGeometry></mxCell>')
        for (px, py), side, lab in ((r["points"][0], r["src_side"], r["src_label"]),
                                    (r["points"][-1], r["dst_side"], r["dst_label"])):
            lab_id += 1
            w = 28
            lx = px + 2 if side == "R" else px - 2 - w
            al = "left" if side == "R" else "right"
            cells.append(f'<mxCell id="l{lab_id}" value="{lab}" style="text;html=1;fontFamily=Arial;fontSize=10;align={al};'
                         f'verticalAlign=bottom;spacing=0;strokeColor=none;fillColor=none;fontColor={LINE};" vertex="1" parent="1">'
                         f'<mxGeometry x="{lx}" y="{py - 13}" width="{w}" height="12" as="geometry"/></mxCell>')
    if LEGEND:
        L = LEGEND
        items = "".join(f'<tr style="height:18px"><td style="width:28px"><div style="width:22px;height:12px;'
                        f'background:{c};border:1px solid {LINE};"></div></td><td>{esc(n)}</td></tr>' for n, c, _ in GROUPS)
        notes = "".join(f'<div style="font-size:10px;line-height:18px;">• {esc(x)}</div>' for x in LEGEND_NOTES)
        val = (f'<div style="padding:6px 10px;font-family:Arial;font-size:11px;"><b>Chú giải</b>'
               f'<table cellpadding="0" cellspacing="0" style="margin-top:4px;">{items}</table>'
               f'<div style="margin-top:8px;">{notes}</div></div>')
        cells.append(f'<mxCell id="legend" value="{esc(val)}" style="rounded=0;html=1;whiteSpace=wrap;overflow=fill;'
                     f'verticalAlign=top;align=left;spacing=0;fillColor=#FFFFFF;strokeColor={LINE};" vertex="1" parent="1">'
                     f'<mxGeometry x="{L["x"]}" y="{L["y"]}" width="{L["w"]}" height="{L["h"]}" as="geometry"/></mxCell>')
    xml = (f'<mxfile host="app.diagrams.net"><diagram id="csdl27" name="CSDL 27 bảng">'
           f'<mxGraphModel dx="1600" dy="900" grid="1" gridSize="8" guides="1" tooltips="1" connect="1" arrows="1" '
           f'fold="1" page="1" pageScale="1" pageWidth="{XMAX}" pageHeight="{YMAX}" math="0" shadow="0">'
           f'<root>{"".join(cells)}</root></mxGraphModel></diagram></mxfile>')
    with open(path, "w", encoding="utf-8") as fh:
        fh.write(xml)


if __name__ == "__main__":
    render_png(os.path.join(OUT_DIR, BASENAME + ".png"))
    render_drawio(os.path.join(OUT_DIR, BASENAME + ".drawio"))
    print("OK", MODE, XMAX, YMAX, "ratio %.2f" % (YMAX / XMAX), len(routes), "routes")
