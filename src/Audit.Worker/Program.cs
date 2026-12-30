using Audit.Worker;
using Audit.Worker.Data;
using Audit.Worker.Services;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts.Events;

var builder = Host.CreateApplicationBuilder(args);

var auditConnection =
    builder.Configuration.GetConnectionString("AuditDb")
    ?? throw new InvalidOperationException("Missing AuditDb connection string.");

builder.Services.AddDbContext<AuditDbContext>(options =>
    options.UseNpgsql(auditConnection));

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName));

builder.Services.AddSingleton<IAuditLogWriter, EfCoreAuditLogWriter>();
builder.Services.AddSingleton<AuditEventHandler>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
