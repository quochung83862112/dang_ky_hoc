using CourseCapacity.Contracts.Grpc;
using Microsoft.EntityFrameworkCore;
using Registration.API.Data;
using Registration.API.Services;
using Shared.Contracts.Events;

var builder = WebApplication.CreateBuilder(args);

var registrationConnection =
    builder.Configuration.GetConnectionString("RegistrationDb")
    ?? throw new InvalidOperationException("Missing RegistrationDb connection string.");

builder.Services.AddDbContext<RegistrationDbContext>(options =>
    options.UseNpgsql(
        registrationConnection,
        npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory_Registration")));

var capacityAddress = builder.Configuration["Services:CourseCapacityGrpc"] ?? "http://localhost:5270";
builder.Services.AddGrpcClient<CourseCapacityGrpc.CourseCapacityGrpcClient>(options =>
{
    options.Address = new Uri(capacityAddress);
});

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName));

builder.Services.AddScoped<ICourseCapacityClient, GrpcCourseCapacityClient>();
builder.Services.AddSingleton<IRegistrationEventPublisher, RabbitMqRegistrationEventPublisher>();
builder.Services.AddScoped<IRegistrationService, RegistrationService>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

builder.Services.AddControllers();
builder.Services.AddAuthorization();
builder.Services.AddOpenApi();

var app = builder.Build();

if (builder.Configuration.GetValue("Database:AutoMigrate", true))
{
    await RegistrationSeeder.InitializeAndSeedAsync(app.Services);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "Registration.API" }));
app.MapControllers();

app.Run();

public partial class Program;
