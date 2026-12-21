/*
 * Điểm khởi chạy SmartStudy.API — All-in-One Host (.NET 8 + SignalR + Static Frontend):
 * - REST API (/api/...), SignalR Hub (/hubs/study-room), Swagger (/swagger)
 * - File tĩnh đã tải lên (wwwroot/uploads: PDF, Avatar)
 * - Toàn bộ giao diện /frontend (HTML/JS/CSS/PWA) phục vụ cùng origin trên cổng 5000 (hoặc biến môi trường PORT trên VPS/Cloud)
 * - Nén Brotli/Gzip cho HTML/JS/CSS/JSON (bỏ qua /hubs để không ảnh hưởng SignalR)
 */
using System.IO.Compression;
using System.Text.Json;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;
using Microsoft.OpenApi.Models;
using SmartStudy.API.Hubs;
using SmartStudy.API.Middlewares;
using SmartStudy.API.Services;
using SmartStudy.Application;
using SmartStudy.Application.Common.Interfaces;
using SmartStudy.Application.Common.Models;
using SmartStudy.Infrastructure;
using SmartStudy.Infrastructure.Persistence;
using SmartStudy.Infrastructure.Persistence.Seed;
using SmartStudy.Infrastructure.Serialization;

// Đảm bảo thư mục wwwroot/uploads tồn tại trước khi khởi tạo WebApplication
var initialWebRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
Directory.CreateDirectory(Path.Combine(initialWebRoot, "uploads", "materials"));
Directory.CreateDirectory(Path.Combine(initialWebRoot, "uploads", "avatars"));

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    WebRootPath = "wwwroot"
});

// Nạp cấu hình bí mật cục bộ (như GoogleSmtp AppPassword) có hỗ trợ Hot-Reload và không đẩy lên Git
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

// Cấu hình Kestrel lắng nghe toàn cục 0.0.0.0:5000 (hoặc biến môi trường PORT khi triển khai trên Cloud như Render.com)
var hasCliUrls = args.Any(a => a.StartsWith("--urls", StringComparison.OrdinalIgnoreCase));
var envAspNetUrls = Environment.GetEnvironmentVariable("ASPNETCORE_URLS");
var cloudPort = Environment.GetEnvironmentVariable("PORT")?.Trim();
if (!hasCliUrls && string.IsNullOrWhiteSpace(envAspNetUrls))
{
    var listenPort = int.TryParse(cloudPort, out var parsedPort) && parsedPort > 0 ? parsedPort : 5000;
    builder.WebHost.UseUrls($"http://0.0.0.0:{listenPort}");
}

// Nhận diện đúng scheme HTTPS + IP thật của client khi đi qua Cloudflare Tunnel / Reverse Proxy / Render
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

const string UniversalCorsPolicy = "SmartStudyUniversalCors";

// CORS mở linh hoạt có hỗ trợ Credentials cho mọi dải IP Wi-Fi LAN, điện thoại và tên miền Cloud (SignalR WebSockets)
builder.Services.AddCors(options =>
{
    options.AddPolicy(UniversalCorsPolicy, policy =>
    {
        policy
            .SetIsOriginAllowed(_ => true)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddSingleton<PresenceTracker>();
builder.Services.AddSingleton<AccountLockHubFilter>();
builder.Services.AddSingleton<RoomPomodoroTracker>();
builder.Services.AddSingleton<RoomWhiteboardTracker>();
builder.Services.AddScoped<IStudyRoomRealtimeNotifier, SignalRRealtimeNotifier>();

// Xác định sớm thư mục /frontend để chia sẻ chung cho StaticFileProvider và AppVersionProvider (OTA Auto-Sync)
var resolvedFrontendRoot = ResolveFrontendDirectory(
    builder.Configuration["FrontendHosting:RootPath"],
    builder.Environment.ContentRootPath,
    AppContext.BaseDirectory);
builder.Services.AddSingleton(new AppVersionProvider(resolvedFrontendRoot));

// Link mở App trên điện thoại (URL HTTPS của VPS/Cloud thật hoặc IP mạng LAN khi chạy Dev)
builder.Services.Configure<MobileAccessOptions>(builder.Configuration.GetSection(MobileAccessOptions.SectionName));
builder.Services.AddSingleton<MobileAccessProvider>();

// Cơ chế Self Keep-Alive Ping định kỳ trên Cloud miễn phí (Render.com)
builder.Services.Configure<KeepAliveOptions>(builder.Configuration.GetSection(KeepAliveOptions.SectionName));
builder.Services.AddHttpClient("SelfKeepAlive");
builder.Services.AddSingleton<SelfKeepAliveService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<SelfKeepAliveService>());

// Nén phản hồi Brotli (ưu tiên) + Gzip: giảm mạnh dung lượng HTML/JS/CSS/JSON trên mạng 4G/Wi-Fi
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(
    [
        "application/manifest+json",
        "image/svg+xml",
        "text/javascript"
    ]);
});
builder.Services.Configure<BrotliCompressionProviderOptions>(options => options.Level = CompressionLevel.Fastest);
builder.Services.Configure<GzipCompressionProviderOptions>(options => options.Level = CompressionLevel.Fastest);

var effectiveWebRoot = builder.Environment.WebRootPath ?? initialWebRoot;
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration, effectiveWebRoot);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
        options.JsonSerializerOptions.Converters.Add(new NullableUtcDateTimeJsonConverter());
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        // Chuẩn hóa lỗi Model Binding sang đúng cấu trúc ApiResponse camelCase
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Dữ liệu đầu vào không hợp lệ." : e.ErrorMessage)
                .Distinct()
                .ToList();

            var response = ApiResponse<object?>.Fail(errors.FirstOrDefault() ?? "Dữ liệu không hợp lệ.", errors);
            return new BadRequestObjectResult(response);
        };
    });

builder.Services
    .AddSignalR(hubOptions =>
    {
        hubOptions.EnableDetailedErrors = builder.Environment.IsDevelopment();
        hubOptions.MaximumReceiveMessageSize = 64 * 1024;
        hubOptions.AddFilter<AccountLockHubFilter>();
    })
    .AddJsonProtocol(protocol =>
    {
        protocol.PayloadSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        protocol.PayloadSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
        protocol.PayloadSerializerOptions.Converters.Add(new NullableUtcDateTimeJsonConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Smart Study Workspace Core API",
        Version = "v1",
        Description = "ASP.NET Core 8 Clean Architecture REST API & SignalR Realtime Hub"
    });

    var securityScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Nhập chuỗi JWT theo cú pháp: Bearer {token}",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Reference = new OpenApiReference
        {
            Type = ReferenceType.SecurityScheme,
            Id = "Bearer"
        }
    };

    c.AddSecurityDefinition("Bearer", securityScheme);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { securityScheme, Array.Empty<string>() }
    });
});

var app = builder.Build();

var activeDatabaseProvider = SmartStudy.Infrastructure.DependencyInjection.ResolveDatabaseProvider(builder.Configuration);

// Khởi chạy tự động tạo bảng và nạp dữ liệu mẫu khi kết nối CSDL (SQL Server hoặc SQLite) sẵn sàng
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbBootstrap");
    try
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        logger.LogInformation("Đang khởi tạo CSDL với chế độ DatabaseProvider = {Provider}...", activeDatabaseProvider);
        await DbSeeder.SeedAsync(dbContext, passwordHasher, effectiveWebRoot, logger);
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Chưa thể khởi tạo tự động CSDL ({Provider}) lúc khởi động. Kiểm tra cấu hình chuỗi kết nối trong appsettings.json.", activeDatabaseProvider);
    }
}

// ForwardedHeaders phải chạy đầu tiên để mọi middleware phía sau thấy đúng scheme https của Cloudflare
app.UseForwardedHeaders();

// Nén mọi phản hồi trừ kênh SignalR /hubs (WebSocket/SSE cần đẩy dữ liệu tức thì, không qua bộ đệm nén)
app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/hubs"),
    branch => branch.UseResponseCompression());

app.UseMiddleware<GlobalExceptionMiddleware>();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Smart Study Workspace API v1");
});

app.UseCors(UniversalCorsPolicy);

var contentTypeProvider = CreateStaticContentTypeProvider();

// Đảm bảo thư mục uploads tồn tại tại WebRoot thực tế (kể cả khi ContentRoot khác thư mục chạy lệnh)
Directory.CreateDirectory(Path.Combine(effectiveWebRoot, "uploads", "materials"));
Directory.CreateDirectory(Path.Combine(effectiveWebRoot, "uploads", "avatars"));

// Phục vụ wwwroot (PDF, Avatar) — cho phép nhúng xem trực tiếp PDF trong thẻ <iframe> của Frontend
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = contentTypeProvider,
    OnPrepareResponse = ctx =>
    {
        ctx.Context.Response.Headers.Append("Access-Control-Allow-Origin", "*");
        if (ctx.File.Name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            ctx.Context.Response.Headers["Content-Disposition"] = "inline";
        }
    }
});

// Phục vụ trực tiếp toàn bộ giao diện /frontend trên cùng cổng 5000 (All-in-One Host)
var frontendPath = resolvedFrontendRoot;

if (frontendPath is not null)
{
    var frontendProvider = new PhysicalFileProvider(frontendPath);

    app.UseDefaultFiles(new DefaultFilesOptions
    {
        FileProvider = frontendProvider,
        RequestPath = "",
        DefaultFileNames = new List<string> { "index.html" }
    });

    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = frontendProvider,
        RequestPath = "",
        ContentTypeProvider = contentTypeProvider,
        OnPrepareResponse = ctx => ApplyFrontendCacheHeaders(ctx.Context.Response, ctx.File.Name)
    });

    app.Logger.LogInformation("Đã gắn giao diện Frontend tại: {FrontendPath}", frontendPath);
}
else
{
    app.Logger.LogWarning("Không tìm thấy thư mục /frontend (chứa index.html). Backend chỉ phục vụ API + SignalR.");
}

app.UseAuthentication();
app.UseAuthorization();

// Endpoint công khai kiểm tra sức khỏe hệ thống, chế độ CSDL và danh sách IP mạng LAN phục vụ kết nối điện thoại / Cloud
app.MapGet("/api/health", (HttpContext httpContext, MobileAccessProvider mobileAccess, SelfKeepAliveService keepAlive) =>
{
    var isLocalClient = MobileAccessProvider.IsLocalNetworkAddress(httpContext.Connection.RemoteIpAddress);
    var lanIps = isLocalClient ? mobileAccess.GetAllLanIpAddresses() : Array.Empty<string>();
    var effectivePort = httpContext.Request.Host.Port ?? mobileAccess.ConfiguredLanPort;
    var lanUrls = lanIps.Select(ip => $"http://{ip}:{effectivePort}").ToList();

    return Results.Ok(ApiResponse<object>.Ok(new
    {
        service = "SmartStudy.API",
        status = "Healthy",
        databaseProvider = activeDatabaseProvider,
        serverTime = DateTime.UtcNow,
        frontendMounted = frontendPath is not null,
        keepAliveEnabled = keepAlive.IsActive,
        lanIps,
        lanUrls,
        primaryLanUrl = lanUrls.FirstOrDefault()
    }, "Backend Core đang hoạt động ổn định."));
});

app.MapControllers();
app.MapHub<StudyRoomHub>("/hubs/study-room");

app.Run();

// Ánh xạ MIME chuẩn cho ES6 Module, PWA Manifest, SVG và PDF
static FileExtensionContentTypeProvider CreateStaticContentTypeProvider()
{
    var provider = new FileExtensionContentTypeProvider();
    provider.Mappings[".webmanifest"] = "application/manifest+json";
    provider.Mappings[".js"] = "application/javascript; charset=utf-8";
    provider.Mappings[".mjs"] = "application/javascript; charset=utf-8";
    provider.Mappings[".css"] = "text/css; charset=utf-8";
    provider.Mappings[".html"] = "text/html; charset=utf-8";
    provider.Mappings[".svg"] = "image/svg+xml";
    provider.Mappings[".pdf"] = "application/pdf";
    return provider;
}

// Dò tìm thư mục /frontend: ưu tiên cấu hình FrontendHosting:RootPath, sau đó đi ngược lên các thư mục cha
static string? ResolveFrontendDirectory(string? configuredPath, params string[] startPaths)
{
    if (!string.IsNullOrWhiteSpace(configuredPath))
    {
        var fullConfiguredPath = Path.GetFullPath(configuredPath, startPaths[0]);
        if (File.Exists(Path.Combine(fullConfiguredPath, "index.html")))
        {
            return fullConfiguredPath;
        }
    }

    foreach (var startPath in startPaths)
    {
        var dir = new DirectoryInfo(startPath);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "frontend");
            if (File.Exists(Path.Combine(candidate, "index.html")))
            {
                return candidate;
            }
            dir = dir.Parent;
        }
    }

    return null;
}

// Bắt buộc chống cache cứng cho HTML, JS, CSS, sw.js, manifest & version.json để OTA Auto-Sync đồng bộ tức thì
static void ApplyFrontendCacheHeaders(HttpResponse response, string fileName)
{
    var lowerName = fileName.ToLowerInvariant();
    if (lowerName == "sw.js"
        || lowerName == "version.json"
        || lowerName.EndsWith(".webmanifest")
        || lowerName.EndsWith(".html")
        || lowerName.EndsWith(".js")
        || lowerName.EndsWith(".mjs")
        || lowerName.EndsWith(".css"))
    {
        response.Headers.CacheControl = "no-cache, no-store, must-revalidate";
        response.Headers.Pragma = "no-cache";
        response.Headers.Expires = "0";
    }
}
