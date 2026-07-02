using EmailCapturePro.Application;
using EmailCapturePro.Infrastructure;
using EmailCapturePro.Worker;
using Serilog;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSerilog((services, configuration) => configuration
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console());

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<EmailSyncWorker>();

var host = builder.Build();
await host.Services.EnsureDatabaseSeededAsync();
await host.RunAsync();
