using CourseCapacity.Service.Data;
using CourseCapacity.Service.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGrpc();

var capacityConnection =
    builder.Configuration.GetConnectionString("CapacityDb")
    ?? throw new InvalidOperationException("Missing CapacityDb connection string.");

builder.Services.AddDbContext<CapacityDbContext>(options =>
    options.UseNpgsql(
        capacityConnection,
        npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory_Capacity")));

builder.Services.AddScoped<ICapacityStore, EfCoreCapacityStore>();

var app = builder.Build();

if (builder.Configuration.GetValue("Database:AutoMigrate", true))
{
    await CapacitySeeder.InitializeAndSeedAsync(app.Services);
}

app.MapGrpcService<CourseCapacityGrpcService>();
app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "CourseCapacity.Service" }));
app.MapGet("/", () => "CourseCapacity.Service gRPC endpoint. Use a gRPC client to communicate.");

app.Run();

public partial class Program;
