namespace EmailCapturePro.Application.Options;

public class EmailCaptureOptions
{
    public const string SectionName = "EmailCapture";

    public string DefaultTenantSlug { get; set; } = "default";
    public int MaxAttachmentSizeBytes { get; set; } = 25_000_000;
    public string[] AllowedExtensions { get; set; } = [".pdf", ".docx", ".xlsx", ".png", ".jpg", ".jpeg", ".eml"];
    public string[] IgnoredFileNamePatterns { get; set; } = ["logo", "signature", "image00", "spacer"];
    public int MinAttachmentSizeBytes { get; set; } = 1024;
    public string TempStoragePath { get; set; } = "./data/attachments";
}

public class EncryptionOptions
{
    public const string SectionName = "Encryption";

    public string Key { get; set; } = string.Empty;
}

public class MFilesOptions
{
    public const string SectionName = "MFiles";

    public string BaseUrl { get; set; } = "http://localhost:8080";
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string DefaultVaultGuid { get; set; } = string.Empty;
    public bool UseMockService { get; set; } = true;
}

public class SyncWorkerOptions
{
    public const string SectionName = "SyncWorker";

    public int DefaultPollingIntervalSeconds { get; set; } = 60;
    public int BatchSize { get; set; } = 20;
}
