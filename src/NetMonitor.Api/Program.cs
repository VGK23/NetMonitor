using Microsoft.EntityFrameworkCore;
using NetMonitor.Infrastructure.Data;

using System.Text.Json.Serialization;
using NetMonitor.Application.Devices;
using NetMonitor.Infrastructure.Repositories;

using NetMonitor.Api.Middleware;
using NetMonitor.Application.Groups;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Serilog đọc cấu hình từ mục "Serilog" trong appsettings.json
builder.Host.UseSerilog((context, services, config) =>
                        config.ReadFrom.Configuration(context.Configuration)
                                .ReadFrom.Services(services)
                                .Enrich.FromLogContext());

// Add services to the container.

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions //enum hiện thành chữ trong JSON vì mặc định enum là số
                            .Converters
                            .Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddSwaggerGen();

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

app.MapControllers();

app.Run();
