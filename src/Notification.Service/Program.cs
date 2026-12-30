using Notification.Service.Hubs;
using Notification.Service.Services;
using Shared.Contracts.Events;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName));

builder.Services.AddSignalR();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.SetIsOriginAllowed(_ => true)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());
});

builder.Services.AddSingleton<IRegistrationNotificationDispatcher, SignalRNotificationDispatcher>();
builder.Services.AddSingleton<RegistrationNotificationHandler>();
builder.Services.AddHostedService<RabbitMqNotificationConsumer>();

var app = builder.Build();

app.UseCors();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "Notification.Service" }));
app.MapGet("/", () => "Notification.Service SignalR Hub is running at " + CourseCapacityHub.HubRoute);
app.MapHub<CourseCapacityHub>(CourseCapacityHub.HubRoute);

app.Run();

public partial class Program;
