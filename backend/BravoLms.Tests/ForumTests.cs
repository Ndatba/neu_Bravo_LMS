using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BravoLms.Api.Common;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Data.Seed;
using BravoLms.Api.Domain;
using BravoLms.Api.Features.Forum;
using BravoLms.Api.Features.Learning;
using BravoLms.Api.Features.Platform;
using BravoLms.Api.Features.Training;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Tests;

/// <summary>
/// Kiểm thử tích hợp Sprint 10 — diễn đàn (FR05-01 → FR05-07): diễn đàn lớp chỉ cho thành viên lớp (AT-12, BR-12),
/// chủ đề/phản hồi/tệp đính kèm (PL-07), sửa bài của mình, chấp nhận câu trả lời, ghim/ẩn ghi AuditLogs, thông báo phản hồi,
/// chỉ đọc/tắt diễn đàn, người đã rời lớp chỉ xem.
/// </summary>
[Collection("db")]
public class ForumTests(DatabaseFixture db, ApiTestHost host) : IClassFixture<ApiTestHost>
{
    private static string Suffix() => Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
    private static DateOnly Today => ClassRules.Today(DateTime.UtcNow);
    private static string? _hash;

    private static async Task<T> Ok<T>(HttpResponseMessage res)
    {
        res.IsSuccessStatusCode.Should().BeTrue(await res.Content.ReadAsStringAsync());
        return (await res.Content.ReadFromJsonAsync<T>())!;
    }

    private static async Task<string> Fails(HttpResponseMessage res, HttpStatusCode expected)
    {
        var body = await res.Content.ReadAsStringAsync();
        res.StatusCode.Should().Be(expected, body);
        return body;
    }

    private static string? DetailOf(string problemJson) =>
        System.Text.Json.JsonDocument.Parse(problemJson).RootElement.GetProperty("detail").GetString();

    private async Task<(int DepartmentId, string[] Usernames, int[] UserIds)> NewTeamAsync(int count)
    {
        await using var ctx = db.CreateContext();
        var code = $"F{Suffix()}";
        var dept = new Department { Code = code, Name = $"Phòng diễn đàn {code}" };
        ctx.Departments.Add(dept);
        await ctx.SaveChangesAsync();
        _hash ??= new PasswordHasher<User>().HashPassword(new User(), DevSeeder.DemoPassword);
        var users = Enumerable.Range(1, count).Select(i => new User
        {
            EmployeeCode = $"{code}{i:00}", Username = $"{code.ToLowerInvariant()}.{i:00}", FullName = $"Học viên {code} {i:00}",
            Email = $"{code.ToLowerInvariant()}.{i:00}@bravo.test", DepartmentId = dept.DepartmentId, PasswordHash = _hash,
            PasswordChangedAt = DateTime.UtcNow.AddDays(-1),
            Roles = [new UserRole { RoleCode = RoleCodes.Employee, GrantedAt = DateTime.UtcNow }],
        }).ToList();
        ctx.Users.AddRange(users);
        await ctx.SaveChangesAsync();
        return (dept.DepartmentId, users.Select(u => u.Username).ToArray(), users.Select(u => u.UserId).ToArray());
    }

    private async Task<int> UserIdAsync(string username)
    {
        await using var ctx = db.CreateContext();
        return await ctx.Users.Where(u => u.Username == username).Select(u => u.UserId).SingleAsync();
    }

    /// <summary>Lớp TK-201 (Blended, GV nội dung gv.minh) do <paramref name="teacher"/> dạy, ngày xa trong tương lai, mở đăng ký cho phòng ban.</summary>
    private async Task<ClassDetail> ClassAsync(HttpClient tm, int departmentId, string teacher)
    {
        var tk = (await tm.GetFromJsonAsync<List<ClassSource>>("/api/classes/sources"))!.Single(s => s.CourseCode == "TK-201");
        var start = Today.AddDays(1500 + Random.Shared.Next(0, 900));
        var cls = await Ok<ClassDetail>(await tm.PostAsJsonAsync("/api/classes",
            new CreateClassRequest(tk.CourseVersionId, $"F10-{Suffix()}", "Lớp kiểm thử diễn đàn", start, start.AddDays(5), 10)));
        var gv = await UserIdAsync(teacher);
        cls = await Ok<ClassDetail>(await tm.PutAsJsonAsync($"/api/classes/{cls.ClassId}/instructors", new SetClassInstructorsRequest([new(gv, true)])));
        foreach (var a in cls.SessionActivities)
        {
            var from = start.ToDateTime(new TimeOnly(18, 0), DateTimeKind.Utc) - ClassRules.LocalOffset;
            cls = await Ok<ClassDetail>(await tm.PostAsJsonAsync($"/api/classes/{cls.ClassId}/sessions",
                new SessionRequest(a.ActivityId, gv, from, from.AddHours(3), "Phòng F10", null, null)));
        }
        await Ok<BatchListItem>(await tm.PostAsJsonAsync("/api/assignments/open",
            new OpenRequest(null, cls.ClassId, TargetTypes.Department, [departmentId], null, DateTime.UtcNow.AddDays(10))));
        return cls;
    }

    private async Task<int> RegisterAsync(string username, int courseId, int classId)
    {
        var me = await host.LoginAsync(username);
        return (await Ok<RegisterResult>(await me.PostAsJsonAsync("/api/catalog/register", new RegisterRequest(courseId, classId)))).EnrollmentId;
    }

    /// <summary>Ghi danh Self-paced trực tiếp (bỏ qua mở đăng ký) vào bản xuất bản của khóa.</summary>
    private async Task<int> EnrollSelfPacedAsync(int userId, string courseCode, string status)
    {
        await using var ctx = db.CreateContext();
        var c = await ctx.Courses.SingleAsync(x => x.Code == courseCode);
        var v = await ctx.CourseVersions.SingleAsync(x => x.CourseId == c.CourseId && x.Status == VersionStatus.Published);
        var e = new Enrollment
        {
            UserId = userId, CourseId = c.CourseId, CourseVersionId = v.CourseVersionId, Source = EnrollmentSources.Self,
            EnrolledAt = DateTime.UtcNow, Status = status, CompletedAt = status == EnrollmentStatus.Completed ? DateTime.UtcNow : null,
            Result = status == EnrollmentStatus.Completed ? EnrollmentResults.Passed : null,
            ProgressPercent = status == EnrollmentStatus.Completed ? 100 : 0,
        };
        ctx.Enrollments.Add(e);
        await ctx.SaveChangesAsync();
        return c.CourseId;
    }

    private static MultipartFormDataContent Form(params (string Key, string? Value)[] fields) => FormWithFile(null, fields);

    private static MultipartFormDataContent FormWithFile(string? fileName, params (string Key, string? Value)[] fields)
    {
        var content = new MultipartFormDataContent();
        foreach (var (k, v) in fields)
            if (v is not null) content.Add(new StringContent(v), k);
        if (fileName is not null)
        {
            var file = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes("%PDF-1.4 tệp thử"));
            file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            content.Add(file, "file", fileName);
        }
        return content;
    }

    private static Task<HttpResponseMessage> NewTopic(HttpClient c, int courseId, int? classId, string title, string content, string? file = null) =>
        c.PostAsync("/api/forum/topics", FormWithFile(file, ("courseId", courseId.ToString()), ("classId", classId?.ToString()),
            ("title", title), ("content", content)));

    private static Task<HttpResponseMessage> NewReply(HttpClient c, int topicId, string content) =>
        c.PostAsync($"/api/forum/topics/{topicId}/replies", Form(("content", content)));

    private static async Task<List<NotificationDto>> NotificationsAsync(HttpClient c) =>
        (await c.GetFromJsonAsync<NotificationPage>("/api/notifications?pageSize=50"))!.Items.ToList();

    private async Task<List<AuditLog>> LogsAsync(long postId)
    {
        await using var ctx = db.CreateContext();
        return await ctx.AuditLogs.Where(a => a.EntityType == "ForumPost" && a.EntityId == postId).OrderBy(a => a.AuditLogId).ToListAsync();
    }

    [Fact]
    public async Task S10_demo_class_forum_members_only_reply_accept_pin_hide()
    {
        var tm = await host.LoginAsync("qldt");
        var (dept, users, userIds) = await NewTeamAsync(3);
        var cls = await ClassAsync(tm, dept, "gv.minh");
        var other = await ClassAsync(tm, dept, "gv.lan");
        var enrollB = await RegisterAsync(users[1], cls.CourseId, cls.ClassId);
        await RegisterAsync(users[0], cls.CourseId, cls.ClassId);
        await RegisterAsync(users[2], other.CourseId, other.ClassId);
        var (a, b, c) = (await host.LoginAsync(users[0]), await host.LoginAsync(users[1]), await host.LoginAsync(users[2]));
        var minh = await host.LoginAsync("gv.minh");
        var lan = await host.LoginAsync("gv.lan");
        var boardUrl = $"/api/forum/board?courseId={cls.CourseId}&classId={cls.ClassId}";

        // Diễn đàn lớp: thành viên được đăng; danh sách diễn đàn của A có diễn đàn chung khóa và diễn đàn lớp
        var board = await Ok<ForumBoard>(await a.GetAsync(boardUrl));
        board.Should().Match<ForumBoard>(x => x.Kind == "CLASS" && x.CanPost && !x.CanModerate && !x.CanConfigure);
        var boards = (await a.GetFromJsonAsync<List<ForumBoard>>("/api/forum/boards"))!;
        boards.Should().Contain(x => x.Kind == "COURSE" && x.CourseId == cls.CourseId)
            .And.Contain(x => x.ClassId == cls.ClassId).And.NotContain(x => x.ClassId == other.ClassId);

        // FR05-03: chủ đề có tệp đính kèm; GV lớp nhận thông báo
        var topic = await Ok<TopicDetail>(await NewTopic(a, cls.CourseId, cls.ClassId, "Hỏi về báo cáo tồn kho",
            "Báo cáo tồn kho cuối kỳ lấy số liệu ở đâu ạ?\r\nEm cảm ơn.", "huong-dan.pdf"));
        var tid = topic.Topic.PostId;
        topic.Topic.Should().Match<ForumPostDto>(t => t.Content == "Báo cáo tồn kho cuối kỳ lấy số liệu ở đâu ạ?\nEm cảm ơn."
            && t.AttachmentName == "huong-dan.pdf" && t.CanEdit && t.EditedAt == null);
        (await NotificationsAsync(minh)).Should().Contain(n => n.Title.Contains("Hỏi về báo cáo tồn kho") && n.Link == $"/forum/topics/{tid}");
        (await a.GetAsync($"/api/forum/posts/{tid}/attachment")).StatusCode.Should().Be(HttpStatusCode.OK);

        // AT-12: học viên lớp khác và GV lớp khác không xem được diễn đàn, chủ đề, tệp; sai lớp/khóa bị chặn (BR-12)
        foreach (var outsider in new[] { c, lan })
        {
            await Fails(await outsider.GetAsync(boardUrl), HttpStatusCode.Forbidden);
            await Fails(await outsider.GetAsync($"/api/forum/topics?courseId={cls.CourseId}&classId={cls.ClassId}"), HttpStatusCode.Forbidden);
            await Fails(await outsider.GetAsync($"/api/forum/topics/{tid}"), HttpStatusCode.Forbidden);
            await Fails(await outsider.GetAsync($"/api/forum/posts/{tid}/attachment"), HttpStatusCode.Forbidden);
            await Fails(await NewReply(outsider, tid, "Chen ngang"), HttpStatusCode.Forbidden);
            await Fails(await NewTopic(outsider, cls.CourseId, cls.ClassId, "Lạc lớp", "x"), HttpStatusCode.Forbidden);
        }
        await Fails(await a.GetAsync($"/api/forum/board?courseId={cls.CourseId + 100000}&classId={cls.ClassId}"), HttpStatusCode.NotFound);
        var erp = await (await tm.GetAsync("/api/forum/boards?all=true")).Content.ReadFromJsonAsync<List<ForumBoard>>();
        var erpId = erp!.First(x => x.CourseCode == "ERP-101").CourseId;
        (await Fails(await tm.GetAsync($"/api/forum/board?courseId={erpId}&classId={cls.ClassId}"), HttpStatusCode.BadRequest))
            .Should().Contain("CLASS_COURSE_MISMATCH");
        // GV lớp khác vẫn tham gia diễn đàn chung khóa nhưng không điều hành
        (await Ok<ForumBoard>(await lan.GetAsync($"/api/forum/board?courseId={cls.CourseId}")))
            .Should().Match<ForumBoard>(x => x.CanPost && !x.CanModerate);

        // FR05-04: phản hồi → người tạo chủ đề và GV nhận thông báo; GV phản hồi → A và B nhận
        await Ok<TopicDetail>(await NewReply(b, tid, "Mình cũng đang thắc mắc."));
        (await NotificationsAsync(a)).Should().Contain(n => n.Title.Contains("đã phản hồi chủ đề: Hỏi về báo cáo tồn kho"));
        var afterGv = await Ok<TopicDetail>(await NewReply(minh, tid, "Lấy ở phân hệ Kho > Báo cáo > Tồn kho."));
        (await NotificationsAsync(b)).Should().Contain(n => n.Title.StartsWith("Lê Văn Minh đã phản hồi"));
        afterGv.Replies.Should().HaveCount(2);
        afterGv.Replies[1].AuthorBadge.Should().Be("GV");
        afterGv.CanAccept.Should().BeTrue("GV phụ trách được xác nhận câu trả lời");
        var replyB = afterGv.Replies[0].PostId;
        var replyGv = afterGv.Replies[1].PostId;

        // Sửa bài: chỉ tác giả; "đã sửa" hiện
        await Fails(await b.PutAsync($"/api/forum/posts/{tid}", Form(("title", "Sửa trộm"), ("content", "x"))), HttpStatusCode.Forbidden);
        await Fails(await minh.PutAsync($"/api/forum/posts/{tid}", Form(("title", "GV sửa"), ("content", "x"))), HttpStatusCode.Forbidden);
        var edited = await Ok<TopicDetail>(await a.PutAsync($"/api/forum/posts/{tid}",
            Form(("title", "Hỏi về báo cáo tồn kho cuối kỳ"), ("content", "Nội dung đã sửa"), ("removeAttachment", "true"))));
        edited.Topic.Should().Match<ForumPostDto>(t => t.Title == "Hỏi về báo cáo tồn kho cuối kỳ" && t.EditedAt != null && t.AttachmentName == null);
        await Fails(await a.GetAsync($"/api/forum/posts/{tid}/attachment"), HttpStatusCode.NotFound);

        // FR05-05: B không chấp nhận được; A chọn câu trả lời của GV; chọn sai chủ đề bị chặn
        await Fails(await b.PutAsJsonAsync($"/api/forum/topics/{tid}/accept", new AcceptRequest(replyGv)), HttpStatusCode.Forbidden);
        var other2 = await Ok<TopicDetail>(await NewTopic(b, cls.CourseId, cls.ClassId, "Chủ đề khác", "Nội dung"));
        (await Fails(await a.PutAsJsonAsync($"/api/forum/topics/{tid}/accept", new AcceptRequest(other2.Topic.PostId)), HttpStatusCode.BadRequest))
            .Should().Contain("INVALID_REPLY");
        var accepted = await Ok<TopicDetail>(await a.PutAsJsonAsync($"/api/forum/topics/{tid}/accept", new AcceptRequest(replyGv)));
        accepted.AcceptedReplyId.Should().Be(replyGv);
        accepted.AcceptedByName.Should().Be($"Học viên {users[0].Split('.')[0].ToUpperInvariant()} 01");
        accepted.AcceptedByStaff.Should().BeFalse();
        accepted.Replies.Single(r => r.PostId == replyGv).IsAccepted.Should().BeTrue();
        (await NotificationsAsync(minh)).Should().Contain(n => n.Title.StartsWith("Câu trả lời của bạn được chọn"));
        // GV xác nhận chuyên môn: đổi sang câu trả lời của B
        var byGv = await Ok<TopicDetail>(await minh.PutAsJsonAsync($"/api/forum/topics/{tid}/accept", new AcceptRequest(replyB)));
        byGv.Should().Match<TopicDetail>(t => t.AcceptedReplyId == replyB && t.AcceptedByStaff && t.AcceptedByName == "Lê Văn Minh");

        // FR05-06: ghim — chỉ người điều hành; chủ đề ghim lên đầu danh sách
        await Fails(await b.PutAsJsonAsync($"/api/forum/topics/{tid}/pin", new PinRequest(true)), HttpStatusCode.Forbidden);
        (await Ok<TopicDetail>(await minh.PutAsJsonAsync($"/api/forum/topics/{tid}/pin", new PinRequest(true)))).IsPinned.Should().BeTrue();
        var list = (await a.GetFromJsonAsync<PagedResult<TopicListItem>>($"/api/forum/topics?courseId={cls.CourseId}&classId={cls.ClassId}"))!;
        list.Items.Select(x => x.TopicId).Should().Equal(tid, other2.Topic.PostId);
        list.Items[0].Should().Match<TopicListItem>(x => x.IsPinned && x.IsResolved && x.ReplyCount == 2 && x.IsMine);

        // Ẩn phản hồi đang được chấp nhận: bắt buộc lý do, bỏ đánh dấu, B chỉ thấy chỗ trống, GV thấy lý do
        await Fails(await b.PostAsJsonAsync($"/api/forum/posts/{replyB}/hide", new HideRequest("x")), HttpStatusCode.Forbidden);
        await Fails(await minh.PostAsJsonAsync($"/api/forum/posts/{replyB}/hide", new HideRequest(" ")), HttpStatusCode.BadRequest);
        var hidden = await Ok<TopicDetail>(await minh.PostAsJsonAsync($"/api/forum/posts/{replyB}/hide", new HideRequest("Lạc đề")));
        hidden.AcceptedReplyId.Should().BeNull();
        hidden.Replies.Single(r => r.PostId == replyB).Should().Match<ForumPostDto>(r => r.IsHidden && r.HiddenReason == "Lạc đề" && r.Content != null);
        var seenByB = await Ok<TopicDetail>(await b.GetAsync($"/api/forum/topics/{tid}"));
        seenByB.Replies.Single(r => r.PostId == replyB).Should().Match<ForumPostDto>(r => r.IsHidden && r.Content == null && r.HiddenReason == null && !r.CanEdit);
        (await NotificationsAsync(b)).Should().Contain(n => n.Title.Contains("đã bị ẩn") && n.Content == "Lý do: Lạc đề");
        await Fails(await b.PutAsync($"/api/forum/posts/{replyB}", Form(("content", "sửa lại"))), HttpStatusCode.Conflict);
        await Fails(await a.PutAsJsonAsync($"/api/forum/topics/{tid}/accept", new AcceptRequest(replyB)), HttpStatusCode.BadRequest);
        (await Ok<TopicDetail>(await minh.PostAsync($"/api/forum/posts/{replyB}/unhide", null))).Replies
            .Single(r => r.PostId == replyB).IsHidden.Should().BeFalse();

        // Ẩn chủ đề: học viên không còn thấy trong danh sách, mở trực tiếp 404
        await Ok<TopicDetail>(await minh.PostAsJsonAsync($"/api/forum/posts/{other2.Topic.PostId}/hide", new HideRequest("Trùng chủ đề")));
        (await a.GetFromJsonAsync<PagedResult<TopicListItem>>($"/api/forum/topics?courseId={cls.CourseId}&classId={cls.ClassId}"))!
            .Items.Should().ContainSingle(x => x.TopicId == tid);
        await Fails(await b.GetAsync($"/api/forum/topics/{other2.Topic.PostId}"), HttpStatusCode.NotFound);
        await Fails(await NewReply(minh, other2.Topic.PostId, "x"), HttpStatusCode.Conflict);
        (await minh.GetFromJsonAsync<PagedResult<TopicListItem>>($"/api/forum/topics?courseId={cls.CourseId}&classId={cls.ClassId}"))!
            .Items.Should().Contain(x => x.TopicId == other2.Topic.PostId && x.IsHidden);

        // Nhật ký điều hành (thao tác điều hành không làm "đã sửa" của phản hồi B)
        (await LogsAsync(tid)).Select(l => l.Action).Should().Equal("POST_ACCEPT", "POST_ACCEPT", "POST_PIN");
        var hideLogs = await LogsAsync(replyB);
        hideLogs.Select(l => l.Action).Should().Equal("POST_HIDE", "POST_UNHIDE");
        hideLogs[0].Note.Should().Be("Lạc đề");
        hideLogs[0].DataJson.Should().Contain("\"wasAccepted\":true");
        seenByB.Replies.Single(r => r.PostId == replyB).EditedAt.Should().BeNull();

        // Tìm không dấu + bộ lọc
        var found = (await a.GetFromJsonAsync<PagedResult<TopicListItem>>(
            $"/api/forum/topics?courseId={cls.CourseId}&classId={cls.ClassId}&keyword=ton%20kho%20cuoi"))!;
        found.Items.Should().ContainSingle(x => x.TopicId == tid);
        (await a.GetFromJsonAsync<PagedResult<TopicListItem>>($"/api/forum/topics?courseId={cls.CourseId}&classId={cls.ClassId}&filter=UNRESOLVED"))!
            .Items.Should().ContainSingle(x => x.TopicId == tid);
        (await a.GetFromJsonAsync<PagedResult<TopicListItem>>($"/api/forum/topics?courseId={cls.CourseId}&classId={cls.ClassId}&filter=RESOLVED"))!
            .Items.Should().BeEmpty();

        // Người đã rút khỏi lớp: chỉ xem (giả định 7)
        (await tm.PostAsJsonAsync($"/api/enrollments/{enrollB}/cancel",
            new CancelEnrollmentRequest(EnrollmentStatus.Withdrawn, "Chuyển công tác"))).IsSuccessStatusCode.Should().BeTrue();
        (await Ok<ForumBoard>(await b.GetAsync(boardUrl))).Should().Match<ForumBoard>(x => !x.CanPost && x.PostBlock == ForumRules.FormerMemberMessage);
        await Fails(await NewReply(b, tid, "Còn đăng được không?"), HttpStatusCode.Forbidden);

        // FR05-07: lớp kết thúc → chỉ đọc (cờ ForumReadOnly do "Kết thúc lớp" đặt); QLĐT tắt diễn đàn → thành viên không vào được
        await Ok<ForumBoard>(await tm.PutAsJsonAsync("/api/forum/board", new BoardSettingsRequest(cls.CourseId, cls.ClassId, true, true)));
        (await Fails(await NewReply(a, tid, "Đăng khi chỉ đọc"), HttpStatusCode.Conflict)).Should().Contain("FORUM_READ_ONLY");
        (await Fails(await NewTopic(minh, cls.CourseId, cls.ClassId, "GV cũng không đăng", "x"), HttpStatusCode.Conflict)).Should().Contain("FORUM_READ_ONLY");
        (await Ok<TopicDetail>(await a.GetAsync($"/api/forum/topics/{tid}"))).CanReply.Should().BeFalse();
        await Fails(await minh.PutAsJsonAsync("/api/forum/board", new BoardSettingsRequest(cls.CourseId, cls.ClassId, false, true)), HttpStatusCode.Forbidden);
        await Ok<ForumBoard>(await tm.PutAsJsonAsync("/api/forum/board", new BoardSettingsRequest(cls.CourseId, cls.ClassId, false, true)));
        DetailOf(await Fails(await a.GetAsync(boardUrl), HttpStatusCode.Forbidden)).Should().Be(ForumRules.ClosedMessage);
        (await Ok<TopicDetail>(await minh.GetAsync($"/api/forum/topics/{tid}"))).Replies.Should().HaveCount(2);
        (await a.GetFromJsonAsync<List<ForumBoard>>("/api/forum/boards"))!.Should().NotContain(x => x.ClassId == cls.ClassId);
        await using var ctx = db.CreateContext();
        (await ctx.AuditLogs.CountAsync(l => l.Action == "FORUM_SETTINGS" && l.EntityType == "Class" && l.EntityId == cls.ClassId)).Should().Be(2);
    }

    [Fact]
    public async Task Course_forum_for_self_paced_learners_and_validation()
    {
        var tm = await host.LoginAsync("qldt");
        var (_, users, ids) = await NewTeamAsync(3);
        var courseId = await EnrollSelfPacedAsync(ids[0], "ERP-101", EnrollmentStatus.InProgress);
        await EnrollSelfPacedAsync(ids[2], "ERP-101", EnrollmentStatus.Completed);
        var (x, y, z) = (await host.LoginAsync(users[0]), await host.LoginAsync(users[1]), await host.LoginAsync(users[2]));
        var lan = await host.LoginAsync("gv.lan");
        var url = $"/api/forum/board?courseId={courseId}";

        (await Ok<ForumBoard>(await x.GetAsync(url))).Should().Match<ForumBoard>(b => b.Kind == "COURSE" && b.DeliveryMode == DeliveryModes.SelfPaced && b.CanPost);
        await Fails(await y.GetAsync(url), HttpStatusCode.Forbidden);
        (await Ok<ForumBoard>(await lan.GetAsync(url))).CanModerate.Should().BeTrue();

        // Kiểm tra dữ liệu: thiếu tiêu đề, tệp .exe
        DetailOf(await Fails(await NewTopic(x, courseId, null, " ", "Nội dung"), HttpStatusCode.BadRequest)).Should().Contain("tiêu đề");
        DetailOf(await Fails(await NewTopic(x, courseId, null, "Có tệp lạ", "Nội dung", "virus.exe"), HttpStatusCode.BadRequest)).Should().Contain("Loại tệp");
        (await Fails(await NewReply(x, 999999, "x"), HttpStatusCode.NotFound)).Should().NotBeNull();

        var t = await Ok<TopicDetail>(await NewTopic(x, courseId, null, "Mẹo dùng phím tắt", "Chia sẻ phím tắt hay dùng"));
        (await NotificationsAsync(lan)).Should().Contain(n => n.Title.Contains("Mẹo dùng phím tắt"));
        await Fails(await NewReply(y, t.Topic.PostId, "x"), HttpStatusCode.Forbidden);

        // Người đã hoàn thành: xem được, không đăng; tác giả còn học thì chấp nhận được câu trả lời của GV
        var seen = await Ok<TopicDetail>(await z.GetAsync($"/api/forum/topics/{t.Topic.PostId}"));
        seen.Should().Match<TopicDetail>(d => !d.CanReply && d.ReplyBlock == ForumRules.FormerMemberMessage && !d.CanAccept);
        await Fails(await NewReply(z, t.Topic.PostId, "x"), HttpStatusCode.Forbidden);
        var gvReply = await Ok<TopicDetail>(await NewReply(lan, t.Topic.PostId, "Ctrl+F3 để tìm nhanh."));
        (await NotificationsAsync(x)).Should().Contain(n => n.Title.StartsWith("Nguyễn Thị Lan đã phản hồi"));
        (await Ok<TopicDetail>(await x.PutAsJsonAsync($"/api/forum/topics/{t.Topic.PostId}/accept", new AcceptRequest(gvReply.Replies[0].PostId))))
            .AcceptedReplyId.Should().Be(gvReply.Replies[0].PostId);
        (await Ok<TopicDetail>(await x.PutAsJsonAsync($"/api/forum/topics/{t.Topic.PostId}/accept", new AcceptRequest(null))))
            .AcceptedReplyId.Should().BeNull();

        // Danh sách diễn đàn: X thấy ERP-101; QLĐT không ở chế độ tất cả thì không thấy diễn đàn mình không tham gia
        (await x.GetFromJsonAsync<List<ForumBoard>>("/api/forum/boards?keyword=tong%20quan"))!
            .Should().ContainSingle(b => b.CourseId == courseId && b.TopicCount >= 1);
        (await tm.GetFromJsonAsync<List<ForumBoard>>("/api/forum/boards?all=true"))!.Should().Contain(b => b.CourseId == courseId && b.CanConfigure);

        // Diễn đàn chung chỉ đọc → không đăng; mở lại
        try
        {
            await Ok<ForumBoard>(await tm.PutAsJsonAsync("/api/forum/board", new BoardSettingsRequest(courseId, null, true, true)));
            await Fails(await NewTopic(x, courseId, null, "Khi chỉ đọc", "x"), HttpStatusCode.Conflict);
            await Fails(await x.PutAsync($"/api/forum/posts/{t.Topic.PostId}", Form(("title", "Sửa"), ("content", "x"))), HttpStatusCode.Conflict);
        }
        finally
        {
            await Ok<ForumBoard>(await tm.PutAsJsonAsync("/api/forum/board", new BoardSettingsRequest(courseId, null, true, false)));
        }
    }
}
