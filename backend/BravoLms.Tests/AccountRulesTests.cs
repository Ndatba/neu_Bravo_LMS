using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using FluentAssertions;

namespace BravoLms.Tests;

/// <summary>Kiểm thử đơn vị: khóa tạm khi đăng nhập sai (NFR-S09) và quy tắc mật khẩu (FR01-04).</summary>
public class AccountRulesTests
{
    private static readonly DateTime Now = new(2027, 1, 10, 3, 0, 0, DateTimeKind.Utc);

    [Fact(DisplayName = "Sai 5 lần liên tiếp → khóa tạm 15 phút")]
    public void Locks_after_max_failures()
    {
        var u = new User();
        for (var i = 1; i <= 4; i++)
        {
            LoginGuard.RegisterFailure(u, Now, 5, 15).Should().BeFalse();
            LoginGuard.IsTemporarilyLocked(u, Now).Should().BeFalse();
        }
        LoginGuard.RegisterFailure(u, Now, 5, 15).Should().BeTrue();
        LoginGuard.IsTemporarilyLocked(u, Now.AddMinutes(14)).Should().BeTrue();
        LoginGuard.IsTemporarilyLocked(u, Now.AddMinutes(15)).Should().BeFalse();
        u.FailedLoginCount.Should().Be(0);
    }

    [Fact(DisplayName = "Đăng nhập đúng xóa bộ đếm sai")]
    public void Success_resets_counter()
    {
        var u = new User();
        LoginGuard.RegisterFailure(u, Now, 5, 15);
        LoginGuard.RegisterFailure(u, Now, 5, 15);
        LoginGuard.RegisterSuccess(u, Now);
        u.FailedLoginCount.Should().Be(0);
        u.LastLoginAt.Should().Be(Now);
        for (var i = 0; i < 4; i++) LoginGuard.RegisterFailure(u, Now, 5, 15).Should().BeFalse();
    }

    [Fact(DisplayName = "Hết thời gian khóa → lần sai tiếp theo đếm lại từ đầu")]
    public void Expired_lockout_is_cleared_on_next_failure()
    {
        var u = new User { LockoutUntil = Now.AddMinutes(-1) };
        LoginGuard.RegisterFailure(u, Now, 5, 15).Should().BeFalse();
        u.LockoutUntil.Should().BeNull();
        u.FailedLoginCount.Should().Be(1);
    }

    [Theory(DisplayName = "Mật khẩu không hợp lệ bị từ chối")]
    [InlineData("abc12")]          // quá ngắn
    [InlineData("abcdefgh")]       // không có số
    [InlineData("12345678")]       // không có chữ
    [InlineData("nv.an2027x")]     // chứa tên đăng nhập
    public void Invalid_passwords(string pw) => PasswordPolicy.Validate(pw, "nv.an").Should().NotBeNull();

    [Fact(DisplayName = "Mật khẩu hợp lệ được chấp nhận")]
    public void Valid_password() => PasswordPolicy.Validate("Hoc@tap2027", "nv.an").Should().BeNull();
}
