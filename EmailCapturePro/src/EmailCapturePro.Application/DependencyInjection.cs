using EmailCapturePro.Application.Abstractions;
using EmailCapturePro.Application.Options;
using EmailCapturePro.Application.Services;
using EmailCapturePro.Application.Services.Management;
using Microsoft.Extensions.DependencyInjection;

namespace EmailCapturePro.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IDocumentClassifier, RuleBasedDocumentClassifier>();
        services.AddScoped<IBusinessPartyDetector, DomainBusinessPartyDetector>();
        services.AddScoped<IEmailProcessingPipeline, EmailProcessingPipeline>();
        services.AddScoped<IMailboxService, MailboxService>();
        services.AddScoped<IDashboardService, DashboardService>();

        return services;
    }
}
