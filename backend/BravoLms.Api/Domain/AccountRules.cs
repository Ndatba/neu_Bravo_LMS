using BravoLms.Api.Data.Entities;

namespace BravoLms.Api.Domain;

/// <summary>Chính sách khóa tạm khi đăng nhập sai (NFR-S09). Tách riêng để kiểm thử đơn vị.</summary>
public static class LoginGuard
{
    public static bool IsTemporarilyLocked(User u, DateTime nowUtc) => u.LockoutUntil > nowUtc;

    /// <summary>Ghi nhận một lần sai; trả true nếu lần này làm tài khoản bị khóa tạm.</summary>
    public static bool RegisterFailure(User u, DateTime nowUtc, int maxFailed, int lockoutMinutes)
    {
        // Hết thời gian khóa cũ thì đếm lại từ đầu
        if (u.LockoutUntil is not null && u.LockoutUntil <= nowUtc) u.LockoutUntil = null;
        u.FailedLoginCount++;
        if (u.FailedLoginCount < maxFailed) return false;
        u.LockoutUntil = nowUtc.AddMinutes(lockoutMinutes);
        u.FailedLoginCount = 0;
        return true;
    }

    public static void RegisterSuccess(User u, DateTime nowUtc)
    {
        u.FailedLoginCount = 0;
        u.LockoutUntil = null;
        u.LastLoginAt = nowUtc;
    }
}

/// <summary>Quy tắc mật khẩu (FR01-04): tối thiểu 8 ký tự, có chữ và số, không trùng tên đăng nhập.</summary>
public static class PasswordPolicy
{
    public const int MinLength = 8;

    public static string? Validate(string password, string username)
    {
        if (string.IsNullOrEmpty(password) || password.Length < MinLength)
            return $"Mật khẩu cần tối thiểu {MinLength} ký tự.";
        if (password.Length > 128) return "Mật khẩu tối đa 128 ký tự.";
        if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            return "Mật khẩu cần có cả chữ và số.";
        if (password.Contains(username, StringComparison.OrdinalIgnoreCase))
            return "Mật khẩu không được chứa tên đăng nhập.";
        return null;
    }
}

public static class Clock
{
    /// <summary>
    /// Giờ UTC cắt về giây. Cột datetime2(0) làm tròn (có thể lên giây sau), nên giá trị so sánh với thời điểm
    /// cấp phiên (PasswordChangedAt) phải cắt trước khi lưu.
    /// </summary>
    public static DateTime UtcNowSeconds()
    {
        var now = DateTime.UtcNow;
        return new DateTime(now.Ticks - now.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);
    }
}
