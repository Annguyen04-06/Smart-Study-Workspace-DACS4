using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using SmartStudy.Application.Common.Interfaces;
using SmartStudy.Application.Common.Models;
using SmartStudy.Infrastructure.ExternalServices;
using SmartStudy.Infrastructure.Identity;
using SmartStudy.Infrastructure.Persistence;
using SmartStudy.Infrastructure.Storage;

namespace SmartStudy.Infrastructure;

/// <summary>
/// Đăng ký toàn bộ dịch vụ tầng Infrastructure: EF Core Multi-Database Provider (mặc định Microsoft SQL Server,
/// tự chuyển sang PostgreSQL bền vững khi có DATABASE_URL/PostgresConnection hoặc SQLite khi đặt DatabaseProvider=Sqlite),
/// JWT Identity (kèm kiểm tra IsLocked tức thì & SignalR query token), Email Sender đa kênh (HTTPS API + Gmail SMTP),
/// Typed HttpClient sang Python FastAPI và Local File Storage.
/// </summary>
public static class DependencyInjection
{
    public const string SqlServerProvider = "SqlServer";
    public const string SqliteProvider = "Sqlite";
    public const string PostgresProvider = "Postgres";
    public const string AccountLockedCode = "ACCOUNT_LOCKED";
    public const string AccountLockedMessage = "Tài khoản của bạn đã bị tạm khóa bởi Quản trị viên.";

    private static readonly JsonSerializerOptions CamelCaseJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// Xác định tên Database Provider hiện hành từ cấu hình (ưu tiên DATABASE_URL/PostgresConnection nếu có;
    /// mặc định 100% là SqlServer cho môi trường Local).
    /// </summary>
    public static string ResolveDatabaseProvider(IConfiguration configuration)
    {
        var configured = configuration["DatabaseProvider"]?.Trim();
        var envDatabaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL")?.Trim();
        var postgresConn = configuration.GetConnectionString("PostgresConnection")?.Trim();

        if (string.Equals(configured, PostgresProvider, StringComparison.OrdinalIgnoreCase)
            || string.Equals(configured, "PostgreSQL", StringComparison.OrdinalIgnoreCase)
            || string.Equals(configured, "Npgsql", StringComparison.OrdinalIgnoreCase))
        {
            return PostgresProvider;
        }

        // Tự nâng cấp từ Sqlite lên Postgres khi Render / Neon / Supabase cấp biến DATABASE_URL (lưu vĩnh viễn)
        if (!string.IsNullOrWhiteSpace(envDatabaseUrl) && IsPostgresUrl(envDatabaseUrl))
        {
            return PostgresProvider;
        }

        if (!string.IsNullOrWhiteSpace(postgresConn) && IsPostgresUrl(postgresConn))
        {
            return PostgresProvider;
        }

        return string.Equals(configured, SqliteProvider, StringComparison.OrdinalIgnoreCase)
            ? SqliteProvider
            : SqlServerProvider;
    }

    private static bool IsPostgresUrl(string value)
    {
        return value.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
            || value.Contains("Host=", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Chuẩn hóa URI postgresql://user:pass@host:port/db?sslmode=require (Neon / Supabase / Render) sang chuỗi kết nối Npgsql.
    /// </summary>
    public static string NormalizePostgresConnectionString(string rawConnection)
    {
        var trimmed = rawConnection.Trim();
        if (!trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            && !trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        var uri = new Uri(trimmed);
        var userInfo = uri.UserInfo.Split(':', 2);
        var username = userInfo.Length > 0 ? Uri.UnescapeDataString(userInfo[0]) : string.Empty;
        var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
        var database = uri.AbsolutePath.TrimStart('/');

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Username = username,
            Password = password,
            Database = database,
            SslMode = SslMode.Require,
            Timeout = 15,
            CommandTimeout = 30
        };

        // Đọc các tham số truy vấn bổ sung như sslmode=disable/prefer/verify-full
        var query = uri.Query.TrimStart('?');
        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = pair.Split('=', 2);
            if (kv.Length == 2 && string.Equals(kv[0], "sslmode", StringComparison.OrdinalIgnoreCase)
                && Enum.TryParse<SslMode>(kv[1], ignoreCase: true, out var sslMode))
            {
                builder.SslMode = sslMode;
            }
        }

        return builder.ConnectionString;
    }

    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration,
        string webRootPath)
    {
        var dbProvider = ResolveDatabaseProvider(configuration);

        if (string.Equals(dbProvider, PostgresProvider, StringComparison.OrdinalIgnoreCase))
        {
            // Bật hành vi timestamp linh hoạt để đồng nhất DateTime.UtcNow với mọi truy vấn hiện có
            AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

            var rawPostgresConn = Environment.GetEnvironmentVariable("DATABASE_URL")?.Trim();
            if (string.IsNullOrWhiteSpace(rawPostgresConn) || !IsPostgresUrl(rawPostgresConn))
            {
                rawPostgresConn = configuration.GetConnectionString("PostgresConnection")?.Trim();
            }
            if (string.IsNullOrWhiteSpace(rawPostgresConn) || !IsPostgresUrl(rawPostgresConn))
            {
                rawPostgresConn = configuration.GetConnectionString("DefaultConnection")?.Trim();
            }
            if (string.IsNullOrWhiteSpace(rawPostgresConn))
            {
                throw new InvalidOperationException("Chưa cấu hình DATABASE_URL hoặc ConnectionStrings:PostgresConnection cho PostgreSQL.");
            }

            var npgsqlConnectionString = NormalizePostgresConnectionString(rawPostgresConn);
            services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(npgsqlConnectionString, npgsqlOptions =>
                {
                    npgsqlOptions.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
                    npgsqlOptions.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorCodesToAdd: null);
                }));
        }
        else if (string.Equals(dbProvider, SqliteProvider, StringComparison.OrdinalIgnoreCase))
        {
            var rawSqliteConn = configuration.GetConnectionString("SqliteConnection");
            if (string.IsNullOrWhiteSpace(rawSqliteConn))
            {
                var defaultConn = configuration.GetConnectionString("DefaultConnection");
                rawSqliteConn = !string.IsNullOrWhiteSpace(defaultConn)
                    && defaultConn.Contains("Data Source=", StringComparison.OrdinalIgnoreCase)
                    && !defaultConn.Contains("Server=", StringComparison.OrdinalIgnoreCase)
                    ? defaultConn
                    : "Data Source=smartstudy_cloud.db";
            }

            // Đảm bảo thư mục chứa tệp cơ sở dữ liệu SQLite tồn tại trước khi kết nối (phục vụ Render/Docker)
            var sqliteBuilder = new SqliteConnectionStringBuilder(rawSqliteConn);
            if (!string.IsNullOrWhiteSpace(sqliteBuilder.DataSource)
                && !string.Equals(sqliteBuilder.DataSource, ":memory:", StringComparison.OrdinalIgnoreCase))
            {
                var fullDbPath = Path.GetFullPath(sqliteBuilder.DataSource);
                var dbDir = Path.GetDirectoryName(fullDbPath);
                if (!string.IsNullOrWhiteSpace(dbDir))
                {
                    Directory.CreateDirectory(dbDir);
                }
                sqliteBuilder.DataSource = fullDbPath;
            }

            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlite(sqliteBuilder.ConnectionString, sqliteOptions =>
                {
                    sqliteOptions.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
                }));
        }
        else
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Chưa cấu hình chuỗi kết nối 'DefaultConnection' trong appsettings.json.");

            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(connectionString, sqlOptions =>
                {
                    sqlOptions.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
                    sqlOptions.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null);
                }));
        }

        services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());

        // Cấu hình JWT Authentication đồng bộ cho cả HTTP Header và SignalR WebSockets (/hubs/study-room)
        var jwtSection = configuration.GetSection(JwtSettings.SectionName);
        services.Configure<JwtSettings>(jwtSection);
        var jwtSettings = jwtSection.Get<JwtSettings>() ?? new JwtSettings();

        services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = false;
                options.SaveToken = true;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtSettings.Audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1)
                };

                options.Events = new JwtBearerEvents
                {
                    // Quy tắc SignalR bắt buộc: Trích xuất JWT từ query string access_token cho kết nối /hubs/study-room
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];
                        var path = context.HttpContext.Request.Path;

                        if (!string.IsNullOrEmpty(accessToken) &&
                            path.StartsWithSegments("/hubs/study-room", StringComparison.OrdinalIgnoreCase))
                        {
                            context.Token = accessToken;
                        }

                        return Task.CompletedTask;
                    },

                    // Kiểm tra trực tiếp cờ IsLocked trong CSDL cho MỌI yêu cầu JWT (HTTP & SignalR)
                    // để tài khoản vừa bị Admin khóa lập tức mất quyền truy cập ngay, không chờ JWT hết hạn
                    OnTokenValidated = async context =>
                    {
                        var rawId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                        if (!int.TryParse(rawId, out var userId))
                        {
                            context.Fail("Phiên đăng nhập không hợp lệ.");
                            return;
                        }

                        var db = context.HttpContext.RequestServices.GetRequiredService<IAppDbContext>();
                        var status = await db.Users
                            .AsNoTracking()
                            .Where(u => u.Id == userId)
                            .Select(u => new { u.IsLocked })
                            .FirstOrDefaultAsync(context.HttpContext.RequestAborted);

                        if (status is null)
                        {
                            context.HttpContext.Items["AuthFailureCode"] = "USER_NOT_FOUND";
                            context.Fail("Tài khoản không còn tồn tại trên hệ thống.");
                            return;
                        }

                        if (status.IsLocked)
                        {
                            context.HttpContext.Items["AuthFailureCode"] = AccountLockedCode;
                            context.Fail(AccountLockedMessage);
                        }
                    },

                    // Chuẩn hóa phản hồi 401 JSON kèm mã ACCOUNT_LOCKED để Frontend tự động đăng xuất ngay
                    OnChallenge = async context =>
                    {
                        if (!context.HttpContext.Items.TryGetValue("AuthFailureCode", out var codeObj)
                            || codeObj is not string failureCode)
                        {
                            return;
                        }

                        context.HandleResponse();
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        context.Response.ContentType = "application/json; charset=utf-8";

                        var message = string.Equals(failureCode, AccountLockedCode, StringComparison.Ordinal)
                            ? AccountLockedMessage
                            : "Tài khoản không còn tồn tại hoặc phiên đăng nhập đã hết hiệu lực.";

                        var payload = ApiResponse<object>.Fail(message, new[] { failureCode, message });
                        payload.Data = new { code = failureCode };
                        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, CamelCaseJsonOptions));
                    }
                };
            });

        services.AddAuthorization();

        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();

        // Đăng ký dịch vụ gửi Email OTP đa kênh (HTTPS Brevo/Resend/Apps Script Relay cho Render Free + Gmail SMTP cho Local/VPS)
        services.Configure<GoogleSmtpSettings>(configuration.GetSection(GoogleSmtpSettings.SectionName));
        services.AddHttpClient("EmailHttpsDelivery", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
        });
        services.AddScoped<IEmailSender, GoogleSmtpEmailSender>();

        // Đăng ký Typed HttpClient giao tiếp sang Python FastAPI Microservice
        services.Configure<AiMicroserviceSettings>(configuration.GetSection(AiMicroserviceSettings.SectionName));
        // Tái sử dụng kết nối TCP keep-alive tới FastAPI (bỏ bắt tay lại mỗi câu hỏi @bot), làm mới định kỳ để cập nhật DNS
        services.AddHttpClient<IAiMicroserviceClient, PythonAiMicroserviceClient>()
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2),
                MaxConnectionsPerServer = 32
            })
            .SetHandlerLifetime(Timeout.InfiniteTimeSpan);

        // Đăng ký lưu trữ tệp cục bộ tại wwwroot/uploads
        services.AddSingleton(new FileStorageOptions { WebRootPath = webRootPath });
        services.AddSingleton<IFileStorageService, LocalFileStorageService>();

        return services;
    }
}
