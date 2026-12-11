using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Data.Seed;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Tests;

/// <summary>
/// CSDL kiểm thử thật trên SQL Server (mặc định .\SQLEXPRESS, CSDL BravoLms27_Test — tạo lại mỗi lần chạy).
/// Đổi bằng biến môi trường BRAVOLMS_TEST_DB. Mỗi test chạy trong transaction riêng và rollback.
/// </summary>
public class DatabaseFixture : IAsyncLifetime
{
    public static string ConnectionString =>
        Environment.GetEnvironmentVariable("BRAVOLMS_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=BravoLms27_Test;Trusted_Connection=True;TrustServerCertificate=True";

    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(ConnectionString).Options);

    public async Task InitializeAsync()
    {
        await using var db = CreateContext();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
        await DevSeeder.SeedAsync(db, new PasswordHasher<User>());
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

[CollectionDefinition("db")]
public class DbCollection : ICollectionFixture<DatabaseFixture>;
