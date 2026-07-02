namespace EmailCapturePro.Application.Abstractions;

/// <summary>
/// Hook prêt à brancher pour scan antivirus des pièces jointes.
/// </summary>
public interface IAntivirusScanner
{
    Task<AntivirusScanResult> ScanAsync(string filePath, CancellationToken cancellationToken = default);
}

public record AntivirusScanResult(bool IsClean, string? ThreatName = null);

public class NoOpAntivirusScanner : IAntivirusScanner
{
    public Task<AntivirusScanResult> ScanAsync(string filePath, CancellationToken cancellationToken = default) =>
        Task.FromResult(new AntivirusScanResult(true));
}
