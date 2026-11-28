using Backend.Data;
using Backend.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddScoped<IAppealService, AppealService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();

app.MapGet("/health", () => Results.Ok("ok"));

app.MapGet("/info", (IWebHostEnvironment env) => Results.Ok(new
{
    app = "ElectronicDeaneryApi",
    title = "Электронная приёмная деканата ИЦТЭ КГЭУ",
    environment = env.EnvironmentName,
    version = "0.3.0-lab10",
    note = "ЛР10: хранение обращений в PostgreSQL через EF Core"
}));

app.MapControllers();

app.Run();
