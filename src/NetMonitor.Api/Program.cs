using Microsoft.EntityFrameworkCore;
using NetMonitor.Infrastructure.Data;

using System.Text.Json.Serialization;
using NetMonitor.Application.Devices;
using NetMonitor.Infrastructure.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions //enum hiện thành chữ trong JSON vì mặc định enum là số
                            .Converters
                            .Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<AppDbContext>(opt => 
opt.UseSqlServer(
    builder.Configuration.GetConnectionString("Default")));

// Khi có ai xin IDeviceRepository, hãy đưa một DeviceRepository, mỗi request một bản 
builder.Services.AddScoped<IDeviceRepository, DeviceRepository>();
builder.Services.AddScoped<IDeviceService, DeviceService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapControllers();

app.Run();
