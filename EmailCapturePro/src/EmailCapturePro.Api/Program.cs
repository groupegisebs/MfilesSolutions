using EmailCapturePro.Api.Middleware;
using EmailCapturePro.Application;
using EmailCapturePro.Infrastructure;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console());

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddRazorPages();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "Email Capture Pro API", Version = "v1" });
});

var app = builder.Build();

await app.Services.EnsureDatabaseSeededAsync();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseSerilogRequestLogging();
app.UseStaticFiles();
app.UseRouting();
app.UseMiddleware<TenantResolutionMiddleware>();

app.MapControllers();
app.MapRazorPages();

app.MapGet("/", () => Results.Redirect("/Index"));

app.Run();
