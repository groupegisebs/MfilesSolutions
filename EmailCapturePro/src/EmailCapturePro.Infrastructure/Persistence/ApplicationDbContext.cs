using EmailCapturePro.Application.Services.Management;
using EmailCapturePro.Domain.Entities;
using EmailCapturePro.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmailCapturePro.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext, IApplicationDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<MailboxConfiguration> MailboxConfigurations => Set<MailboxConfiguration>();
    public DbSet<EmailMessage> EmailMessages => Set<EmailMessage>();
    public DbSet<EmailAttachment> EmailAttachments => Set<EmailAttachment>();
    public DbSet<CaptureRule> CaptureRules => Set<CaptureRule>();
    public DbSet<MFilesMapping> MFilesMappings => Set<MFilesMapping>();
    public DbSet<BusinessParty> BusinessParties => Set<BusinessParty>();
    public DbSet<ProcessingJob> ProcessingJobs => Set<ProcessingJob>();
    public DbSet<ProcessingLog> ProcessingLogs => Set<ProcessingLog>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}

public class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.HasIndex(x => x.Slug).IsUnique();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Slug).HasMaxLength(100).IsRequired();
    }
}

public class MailboxConfigurationConfiguration : IEntityTypeConfiguration<MailboxConfiguration>
{
    public void Configure(EntityTypeBuilder<MailboxConfiguration> builder)
    {
        builder.Property(x => x.EmailAddress).HasMaxLength(320).IsRequired();
        builder.Property(x => x.DisplayName).HasMaxLength(200);
        builder.HasIndex(x => new { x.TenantId, x.EmailAddress }).IsUnique();
    }
}

public class EmailMessageConfiguration : IEntityTypeConfiguration<EmailMessage>
{
    public void Configure(EntityTypeBuilder<EmailMessage> builder)
    {
        builder.Property(x => x.ExternalMessageId).HasMaxLength(500).IsRequired();
        builder.HasIndex(x => new { x.MailboxConfigurationId, x.ExternalMessageId }).IsUnique();
    }
}

public class EmailAttachmentConfiguration : IEntityTypeConfiguration<EmailAttachment>
{
    public void Configure(EntityTypeBuilder<EmailAttachment> builder)
    {
        builder.Property(x => x.FileName).HasMaxLength(500).IsRequired();
        builder.Property(x => x.FileHash).HasMaxLength(128).IsRequired();
        builder.HasIndex(x => x.FileHash);
    }
}

public class ProcessingJobConfiguration : IEntityTypeConfiguration<ProcessingJob>
{
    public void Configure(EntityTypeBuilder<ProcessingJob> builder)
    {
        builder.Property(x => x.CorrelationId).HasMaxLength(64).IsRequired();
        builder.HasIndex(x => x.IdempotencyKey).IsUnique();
        builder.HasIndex(x => x.Status);
    }
}

public class ProcessingLogConfiguration : IEntityTypeConfiguration<ProcessingLog>
{
    public void Configure(EntityTypeBuilder<ProcessingLog> builder)
    {
        builder.Property(x => x.Step).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Message).HasMaxLength(2000).IsRequired();
    }
}

public class CaptureRuleConfiguration : IEntityTypeConfiguration<CaptureRule>
{
    public void Configure(EntityTypeBuilder<CaptureRule> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.Priority });
    }
}

public class MFilesMappingConfiguration : IEntityTypeConfiguration<MFilesMapping>
{
    public void Configure(EntityTypeBuilder<MFilesMapping> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.VaultId).HasMaxLength(100).IsRequired();
    }
}

public class BusinessPartyConfiguration : IEntityTypeConfiguration<BusinessParty>
{
    public void Configure(EntityTypeBuilder<BusinessParty> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(300).IsRequired();
    }
}
