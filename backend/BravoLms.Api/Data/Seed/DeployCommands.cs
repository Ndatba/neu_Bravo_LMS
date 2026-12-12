using BravoLms.Api.Common;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Data.Seed;

/// <summary>
/// Lệnh chạy một lần khi triển khai (S12), không mở cổng web:
/// <list type="bullet">
/// <item><c>migrate</c> — tạo/cập nhật CSDL; chạy bằng chuỗi kết nối của người quản trị CSDL, không phải tài khoản của ứng dụng.</item>
/// <item><c>create-admin &lt;tên đăng nhập&gt; &lt;email&gt;</c> — tạo tài khoản QTH đầu tiên; mật khẩu đọc từ biến môi trường
/// <see cref="PasswordVariable"/> để không nằm trong lịch sử lệnh.</item>
/// <item><c>seed-demo</c> — thêm dữ liệu trình diễn (<see cref="DemoSeeder"/>); chỉ chạy ở Development.</item>
/// </list>
/// </summary>
public static class DeployCommands
{
    public const string PasswordVariable = "BRAVOLMS_ADMIN_PASSWORD";

    public static bool IsCommand(string[] args) => args is ["migrate", ..] or ["create-admin", ..] or ["seed-demo", ..];

    public static async Task<int> RunAsync(string[] args, IServiceProvider services)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8; // cửa sổ lệnh Windows mặc định không hiện được tiếng Việt
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (args[0] == "migrate")
        {
            await db.Database.MigrateAsync();
            Console.WriteLine("Đã cập nhật cấu trúc CSDL.");
            return 0;
        }
        if (args[0] == "seed-demo")
        {
            var env = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
            if (!env.IsDevelopment())
            {
                Console.Error.WriteLine("seed-demo chỉ chạy ở môi trường Development: dữ liệu này có tài khoản dùng mật khẩu demo.");
                return 2;
            }
            Console.WriteLine(await new DemoSeeder(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>(),
                scope.ServiceProvider.GetRequiredService<FileStorage>(), Path.Combine(env.ContentRootPath, "Data", "Seed", "demo")).RunAsync());
            return 0;
        }
        if (args.Length < 3)
        {
            Console.Error.WriteLine("Cách dùng: create-admin <tên đăng nhập> <email>");
            return 2;
        }
        var problem = await CreateFirstAdminAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>(),
            args[1], args[2], Environment.GetEnvironmentVariable(PasswordVariable) ?? "");
        if (problem is not null)
        {
            Console.Error.WriteLine(problem);
            return 1;
        }
        Console.WriteLine($"Đã tạo tài khoản quản trị '{args[1]}'.");
        return 0;
    }

    /// <summary>Tạo QTH đầu tiên. Trả lý do từ chối, hoặc null nếu thành công. Đã có QTH thì từ chối: dùng trang quản trị.</summary>
    public static async Task<string?> CreateFirstAdminAsync(AppDbContext db, IPasswordHasher<User> hasher,
        string username, string email, string password, CancellationToken ct = default)
    {
        if (await db.UserRoles.AnyAsync(r => r.RoleCode == RoleCodes.Admin, ct))
            return "Hệ thống đã có tài khoản quản trị. Tạo thêm tài khoản ở trang Quản trị hệ thống.";
        if (PasswordPolicy.Validate(password, username) is { } weak)
            return $"{weak} (đặt mật khẩu ở biến môi trường {PasswordVariable})";

        var dept = await db.Departments.OrderBy(d => d.DepartmentId).FirstOrDefaultAsync(ct)
                   ?? db.Departments.Add(new Department { Code = "PDT", Name = "Phòng Đào tạo" }).Entity;
        var user = new User
        {
            EmployeeCode = "ADMIN", Username = username, FullName = "Quản trị hệ thống", Email = email,
            Department = dept, PasswordChangedAt = Clock.UtcNowSeconds(),
            Roles = [new UserRole { RoleCode = RoleCodes.Admin, GrantedAt = DateTime.UtcNow }],
        };
        user.PasswordHash = hasher.HashPassword(user, password);
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        return null;
    }
}
