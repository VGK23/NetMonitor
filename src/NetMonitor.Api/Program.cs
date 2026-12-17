using Microsoft.EntityFrameworkCore;
using NetMonitor.Infrastructure.Data;

using System.Text.Json.Serialization;
using NetMonitor.Application.Devices;
using NetMonitor.Infrastructure.Repositories;

using NetMonitor.Api.Middleware;
using NetMonitor.Application.Groups;
using Serilog;

using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using NetMonitor.Api.Auth;
using NetMonitor.Application.Auth;
using NetMonitor.Infrastructure.Security;

using NetMonitor.Api.Monitoring;
using NetMonitor.Application.Monitoring;
using NetMonitor.Infrastructure.Monitoring;

using NetMonitor.Application.Stats;

var builder = WebApplication.CreateBuilder(args);

// Serilog đọc cấu hình từ mục "Serilog" trong appsettings.json
builder.Host.UseSerilog((context, services, config) =>
                        config.ReadFrom.Configuration(context.Configuration)
                                .ReadFrom.Services(services)
                                .Enrich.FromLogContext());

// Jwt: đọc và kiểm tra cấu hình ngay khi khởi động, thiếu khóa thì báo lỗi rõ ràng
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwt.Key) || Encoding.UTF8.GetByteCount(jwt.Key) < 32)
    throw new InvalidOperationException(
        "Thiếu Jwt:Key hoặc khóa quá ngắn (cần ít nhất 32 ký tự). Đặt bằng: dotnet user-secrets set \"Jwt:Key\" \"...\" --project src/NetMonitor.Api");
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // Giữ nguyên tên claim như trong token (sub, name, role)

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = AppClaims.Name,
            RoleClaimType = AppClaims.Role
        };
    });
    
// Bảo mật theo mặc định: endpoint nào không khai báo gì thì cũng phải đanwg nhập
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder()
    .RequireAuthenticatedUser()
    .Build());

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions //enum hiện thành chữ trong JSON vì mặc định enum là số
                            .Converters
                            .Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Dán token lấy từ /api/auth/login (Không cần gõ chữ Bearer)."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});


// Xử lí lỗi tập trung - đây chỉ là bước đăng ký, bật ở UseExceptionHandler()
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddDbContext<AppDbContext>(opt => 
opt.UseSqlServer(
    builder.Configuration.GetConnectionString("Default")));

// Khi có ai xin IDeviceRepository, hãy đưa một DeviceRepository, mỗi request một bản 
builder.Services.AddScoped<IDeviceRepository, DeviceRepository>();
builder.Services.AddScoped<IDeviceService, DeviceService>();
builder.Services.AddScoped<IDeviceGroupRepository, DeviceGroupRepository>();
builder.Services.AddScoped<IDeviceGroupService, DeviceGroupService>();

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
builder.Services.AddSingleton<ITokenService, JwtTokenService>();

// Giám sát thiết bị định kỳ
var monitoring = builder.Configuration.GetSection("Monitoring").Get<MonitoringOptions>() ?? new MonitoringOptions();
builder.Services.AddSingleton(monitoring);
builder.Services.AddScoped<IMonitoringRepository, MonitoringRepository>();
builder.Services.AddScoped<IDeviceMonitor, DeviceMonitor>();
builder.Services.AddSingleton<IDeviceChecker, DeviceChecker>();
builder.Services.AddHostedService<DeviceMonitorWorker>(); // .NET khởi động DeviceMonitorWorker cùng ứng dụng

builder.Services.AddHostedService<CheckLogCleaupWorker>();

builder.Services.AddScoped<IStatsRepository, StatsRepository>();
builder.Services.AddScoped<IStatsService, StatsService>();

var app = builder.Build();

 // mỗi request ghi một dòng: method, đường dẫn, mã trả về, thời gian 
app.UseSerilogRequestLogging();

// Bắt mọi exception từ các bước phía sau
app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthentication(); // đọc token, biết "bạn là ai"
app.UseAuthorization(); // kiểm tra "bạn có được phép không"

app.MapControllers();

// Tạo Admin đầu tiên nếu bảng Users đang trống
await AdminSeeder.SeedAsync(app.Services, app.Configuration, app.Logger);

app.Run();
