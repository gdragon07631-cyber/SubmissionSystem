using Microsoft.EntityFrameworkCore;
using SubmissionSystem.Shared.Data;
using SubmissionSystem.Shared.Messaging;
using SubmissionSystem.Worker;
using SubmissionSystem.Worker.Services;

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName));
builder.Services.Configure<GradingOptions>(
    builder.Configuration.GetSection(GradingOptions.SectionName));

builder.Services.AddSingleton<IGradingRuleEvaluator, SimulatedGradingEvaluator>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
