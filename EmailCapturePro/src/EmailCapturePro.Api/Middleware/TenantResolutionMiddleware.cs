using EmailCapturePro.Application.Services;
using EmailCapturePro.Infrastructure;
using EmailCapturePro.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EmailCapturePro.Api.Middleware;

public class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, ApplicationDbContext db, ITenantContext tenantContext, IConfiguration configuration)
    {
        var slug = configuration["EmailCapture:DefaultTenantSlug"] ?? "default";
        if (context.Request.Headers.TryGetValue("X-Tenant-Slug", out var headerSlug) && !string.IsNullOrWhiteSpace(headerSlug))
            slug = headerSlug!;

        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Slug == slug && t.IsActive);
        if (tenant is null)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new { error = $"Tenant '{slug}' not found." });
            return;
        }

        if (tenantContext is TenantContext tc)
            tc.TenantId = tenant.Id;

        await _next(context);
    }
}
