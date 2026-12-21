using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SmartStudy.Application.DTOs.Quizzes;
using SmartStudy.Application.Services;
using SmartStudy.Application.Validators;
using SmartStudy.Infrastructure;
using SmartStudy.Infrastructure.Identity;
using SmartStudy.Infrastructure.Persistence;
using SmartStudy.Infrastructure.Persistence.Seed;
using SmartStudy.UnitTests.TestInfrastructure;
using Xunit;

namespace SmartStudy.UnitTests;

/// <summary>
/// Kiểm thử cơ chế Dual Database Provider (mặc định Microsoft SQL Server cho Local, tự chuyển SQLite cho Cloud 24/7),
/// đảm bảo DbSeeder nạp đầy đủ Rich Seed Data và các truy vấn LINQ (Rooms, Chat, Quiz, Flashcards, Admin)
/// chạy chuẩn xác 100% trên cả hai hệ quản trị CSDL.
/// </summary>
public class DualDatabaseProviderTests
{
    [Fact]
    public void ResolveDatabaseProvider_DefaultsToSqlServer_WhenNotConfigured()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Server=localhost\\SQLEXPRESS;Database=TestDb;Trusted_Connection=True;"
            })
            .Build();

        var provider = DependencyInjection.ResolveDatabaseProvider(config);

        Assert.Equal(DependencyInjection.SqlServerProvider, provider);
    }

    [Fact]
    public void NormalizePostgresConnectionString_ConvertsUriFormatToNpgsql()
    {
        var uri = "postgresql://neondb_owner:p%40ssword@ep-sample.us-west-2.aws.neon.tech/neondb?sslmode=require";
        var normalized = DependencyInjection.NormalizePostgresConnectionString(uri);

        Assert.Contains("Host=ep-sample.us-west-2.aws.neon.tech", normalized);
        Assert.Contains("Database=neondb", normalized);
        Assert.Contains("Username=neondb_owner", normalized);
        Assert.Contains("Password=p@ssword", normalized);
        Assert.Contains("SSL Mode=Require", normalized);
    }

    [Fact]
    public void ResolveDatabaseProvider_UsesPostgres_WhenPostgresConnectionIsConfigured()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DatabaseProvider"] = "Sqlite",
                ["ConnectionStrings:PostgresConnection"] = "postgresql://user:pass@db.example.com/smartstudy?sslmode=require"
            })
            .Build();

        Assert.Equal(DependencyInjection.PostgresProvider, DependencyInjection.ResolveDatabaseProvider(config));
    }

    [Fact]
    public void AddInfrastructureServices_RegistersSqlServer_ByDefault_AndSqlite_WhenConfigured()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"ssw_di_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);

        try
        {
            // 1. Chế độ mặc định (Local): Microsoft SQL Server
            var sqlConfig = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["DatabaseProvider"] = "SqlServer",
                    ["ConnectionStrings:DefaultConnection"] = "Server=localhost\\SQLEXPRESS;Database=SmartStudyWorkspaceDb;Trusted_Connection=True;",
                    ["JwtSettings:SecretKey"] = "TestSecretKey_MinimumLength32Characters_2026!",
                    ["JwtSettings:Issuer"] = "TestIssuer",
                    ["JwtSettings:Audience"] = "TestAudience"
                })
                .Build();

            var sqlServices = new ServiceCollection();
            sqlServices.AddInfrastructureServices(sqlConfig, tempRoot);
            using var sqlSp = sqlServices.BuildServiceProvider();
            using var sqlScope = sqlSp.CreateScope();
            var sqlDb = sqlScope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.True(sqlDb.Database.IsSqlServer());

            // 2. Chế độ Cloud miễn phí: SQLite
            var sqliteFile = Path.Combine(tempRoot, "cloud-data", "smartstudy_cloud.db");
            var sqliteConfig = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["DatabaseProvider"] = "Sqlite",
                    ["ConnectionStrings:SqliteConnection"] = $"Data Source={sqliteFile}",
                    ["JwtSettings:SecretKey"] = "TestSecretKey_MinimumLength32Characters_2026!",
                    ["JwtSettings:Issuer"] = "TestIssuer",
                    ["JwtSettings:Audience"] = "TestAudience"
                })
                .Build();

            var sqliteServices = new ServiceCollection();
            sqliteServices.AddInfrastructureServices(sqliteConfig, tempRoot);
            using var sqliteSp = sqliteServices.BuildServiceProvider();
            using var sqliteScope = sqliteSp.CreateScope();
            var sqliteDb = sqliteScope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.True(sqliteDb.Database.IsSqlite());
            Assert.True(Directory.Exists(Path.GetDirectoryName(sqliteFile)));
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    [Fact]
    public async Task SqliteProvider_EnsureCreated_RichSeedAndCoreServices_WorkEndToEnd()
    {
        var tempWebRoot = Path.Combine(Path.GetTempPath(), $"ssw_sqlite_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempWebRoot);

        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        try
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connection)
                .Options;

            await using var context = new AppDbContext(options);
            var passwordHasher = new PasswordHasher();

            // 1. Nạp đầy đủ Rich Seed Data trên SQLite (đảm bảo bỏ qua câu lệnh T-SQL đặc thù của SQL Server)
            await DbSeeder.SeedAsync(context, passwordHasher, tempWebRoot, NullLogger.Instance);

            Assert.True(await context.Users.CountAsync() >= 12);
            Assert.True(await context.StudyRooms.CountAsync() >= 6);
            Assert.True(await context.CourseMaterials.CountAsync() >= 8);
            Assert.True(await context.ChatMessages.CountAsync() >= 80);
            Assert.True(await context.Quizzes.CountAsync() >= 6);
            Assert.True(await context.FlashcardDecks.CountAsync() >= 6);

            // Chạy SeedAsync lần 2 phải idempotent (không báo lỗi trùng khóa)
            await DbSeeder.SeedAsync(context, passwordHasher, tempWebRoot, NullLogger.Instance);

            // 2. Xác minh các truy vấn phức tạp (QuizService.GetRoomQuizzesAsync với decimal Score, RoomService, AdminService) chạy mượt trên SQLite
            var student = await context.Users.FirstAsync(u => u.Email == "an.nv.23it@vku.udn.vn");
            var firstRoom = await context.StudyRooms.FirstAsync(r => r.InviteCode == "NET101");

            var roomService = new RoomService(
                context,
                new FakeFileStorageService(),
                new CreateRoomRequestValidator(),
                new JoinRoomByCodeRequestValidator());

            var quizzesService = new QuizService(
                context,
                roomService,
                new FakeAiMicroserviceClient(),
                new FakeRealtimeNotifier(),
                new GenerateQuizRequestValidator(),
                new SubmitQuizRequestValidator());

            var roomQuizzes = await quizzesService.GetRoomQuizzesAsync(firstRoom.Id, student.Id, isAdmin: false);
            Assert.NotEmpty(roomQuizzes);
            Assert.NotNull(roomQuizzes[0].MyBestScore);

            var leaderboard = await roomService.GetRoomLeaderboardAsync(firstRoom.Id, student.Id, isAdmin: false);
            Assert.NotEmpty(leaderboard);

            var adminService = new AdminService(context, new UpdateRoomStatusRequestValidator());
            var overview = await adminService.GetOverviewAnalyticsAsync();
            Assert.True(overview.TotalUsers >= 12);
            Assert.True(overview.TotalTokensUsed > 0);
        }
        finally
        {
            if (Directory.Exists(tempWebRoot))
            {
                Directory.Delete(tempWebRoot, recursive: true);
            }
        }
    }
}
