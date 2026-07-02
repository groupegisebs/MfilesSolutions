using EmailCapturePro.Application.Abstractions;
using EmailCapturePro.Application.Options;
using EmailCapturePro.Application.Services;
using EmailCapturePro.Application.Services.Management;
using EmailCapturePro.Domain.Entities;
using EmailCapturePro.Infrastructure.EmailConnectors;
using EmailCapturePro.Infrastructure.MFiles;
using EmailCapturePro.Infrastructure.Persistence;
using EmailCapturePro.Infrastructure.Repositories;
using EmailCapturePro.Infrastructure.Security;
using EmailCapturePro.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EmailCapturePro.Infrastructure;

public class TenantContext : ITenantContext
{
    public Guid TenantId { get; set; }
}

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<EmailCaptureOptions>(configuration.GetSection(EmailCaptureOptions.SectionName));
        services.Configure<EncryptionOptions>(configuration.GetSection(EncryptionOptions.SectionName));
        services.Configure<MFilesOptions>(configuration.GetSection(MFilesOptions.SectionName));
        services.Configure<SyncWorkerOptions>(configuration.GetSection(SyncWorkerOptions.SectionName));

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

        services.AddDbContext<ApplicationDbContext>(options =>
        {
            if (connectionString.Contains("Host=", StringComparison.OrdinalIgnoreCase))
                options.UseNpgsql(connectionString);
            else
                options.UseSqlServer(connectionString);
        });

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<ITenantContext, TenantContext>();

        services.AddScoped<ISecretEncryptionService, AesSecretEncryptionService>();
        services.AddScoped<IAttachmentStorageService, LocalAttachmentStorageService>();
        services.AddScoped<IMailboxRepository, MailboxRepository>();
        services.AddScoped<IProcessingJobRepository, ProcessingJobRepository>();
        services.AddScoped<IEmailMessageRepository, EmailMessageRepository>();
        services.AddScoped<ICaptureRuleRepository, CaptureRuleRepository>();
        services.AddScoped<IBusinessPartyRepository, BusinessPartyRepository>();
        services.AddScoped<IMFilesMappingRepository, MFilesMappingRepository>();

        services.AddScoped<ImapEmailConnector>();
        services.AddScoped<MicrosoftGraphEmailConnector>();
        services.AddScoped<GmailEmailConnector>();
        services.AddScoped<IEmailConnectorFactory, EmailConnectorFactory>();

        var useMock = configuration.GetValue<bool>($"{MFilesOptions.SectionName}:UseMockService", true);
        if (useMock)
            services.AddScoped<IMFilesService, MockMFilesService>();
        else
        {
            services.AddHttpClient<MFilesRestService>();
            services.AddScoped<IMFilesService, MFilesRestService>();
        }

        return services;
    }

    public static async Task EnsureDatabaseSeededAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();

        if (!await db.Tenants.AnyAsync())
        {
            var tenant = new Tenant
            {
                Name = "Default Tenant",
                Slug = "default",
                IsActive = true
            };
            db.Tenants.Add(tenant);

            db.CaptureRules.AddRange(
                new CaptureRule
                {
                    TenantId = tenant.Id,
                    Name = "Factures fournisseur",
                    Priority = 1,
                    TargetDocumentType = Domain.Enums.DocumentType.SupplierInvoice,
                    SubjectContains = "facture",
                    FileNamePattern = ".*\\.(pdf|PDF)$",
                    KeywordsJson = "invoice,facture,avoir"
                },
                new CaptureRule
                {
                    TenantId = tenant.Id,
                    Name = "Bons de commande",
                    Priority = 2,
                    TargetDocumentType = Domain.Enums.DocumentType.PurchaseOrder,
                    SubjectContains = "commande",
                    KeywordsJson = "purchase order,bon de commande,po-"
                },
                new CaptureRule
                {
                    TenantId = tenant.Id,
                    Name = "Contrats",
                    Priority = 3,
                    TargetDocumentType = Domain.Enums.DocumentType.Contract,
                    KeywordsJson = "contrat,contract,agreement"
                });

            db.MFilesMappings.AddRange(
                new MFilesMapping
                {
                    TenantId = tenant.Id,
                    Name = "Default document mapping",
                    VaultId = "default-vault",
                    ObjectTypeId = 0,
                    ClassId = 0,
                    WorkflowId = 100,
                    WorkflowStateId = 1,
                    IsDefault = true,
                    PropertiesJson = "{\"Source\":\"EmailCapturePro\"}"
                },
                new MFilesMapping
                {
                    TenantId = tenant.Id,
                    Name = "Supplier invoice mapping",
                    VaultId = "default-vault",
                    ObjectTypeId = 0,
                    ClassId = 10,
                    DocumentType = Domain.Enums.DocumentType.SupplierInvoice,
                    WorkflowId = 100,
                    WorkflowStateId = 2,
                    PropertiesJson = "{\"ClassAlias\":\"SupplierInvoice\"}"
                });

            db.BusinessParties.AddRange(
                new BusinessParty
                {
                    TenantId = tenant.Id,
                    Name = "Acme Supplies",
                    Type = Domain.Enums.BusinessPartyType.Supplier,
                    EmailDomains = "acme-supplies.com,acme.com",
                    Keywords = "acme,fournisseur acme"
                },
                new BusinessParty
                {
                    TenantId = tenant.Id,
                    Name = "Contoso Client",
                    Type = Domain.Enums.BusinessPartyType.Client,
                    EmailDomains = "contoso.com",
                    Keywords = "contoso"
                });

            await db.SaveChangesAsync();
        }
    }
}
